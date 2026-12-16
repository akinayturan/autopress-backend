using System.Net;
using System.Text.RegularExpressions;
using AutoPress.Models.Comments;
using AutoPress.Models.Posts;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AutoPress.Services.WordPressWxr;

public sealed record WordPressWxrImportOptions
{
    public required string XmlPath { get; init; }
    public required string SiteKey { get; init; }
    public bool DryRun { get; init; }
    public bool PreviewNewSite { get; init; }

    /// <summary>
    /// Optional local directory containing extracted WordPress uploads, keyed by the
    /// relative path stored in _wp_attached_file (e.g. "2017/04/image.jpg").
    /// When omitted, every attachment is reported as a missing file.
    /// </summary>
    public string? UploadsSourceDir { get; init; }

    /// <summary>
    /// Optional served uploads root (the folder behind the API's /uploads request path).
    /// Files found in <see cref="UploadsSourceDir"/> are copied to
    /// "&lt;MediaTargetDir&gt;/&lt;siteKey&gt;/&lt;relative path&gt;".
    /// </summary>
    public string? MediaTargetDir { get; init; }

    /// <summary>Public URL prefix of the uploads root used for copied media.</summary>
    public string MediaRequestPath { get; init; } = "/uploads";
}

/// <summary>
/// Offline WordPress WXR importer for one explicitly registered site.
/// Unlike the REST-based <see cref="WordPressImportService"/>, this importer
/// reads a local export file, targets a site strictly by its site key (never
/// the default website), preserves single-language content verbatim (no
/// title/content language splitting), keeps non-public states non-public, and
/// never triggers publishing jobs.
/// </summary>
public sealed partial class WordPressWxrImportService(AppDbContext db)
{
    private static readonly HashSet<string> ReservedFirstSegments = new(StringComparer.OrdinalIgnoreCase)
    {
        "sayfa", "kategori", "etiket", "arama", "404",
        "rss.xml", "rss", "feed", "feed.xml",
        "sitemap.xml", "sitemap_index.xml", "sitemap", "robots.txt", "robots",
        "uploads", "api", "admin", "wp-admin", "wp-json", "wp-content",
        "assets", "_astro", "index", "index.html", "favicon.ico",
        "page", "pages", "category", "categories", "tag", "tags", "search"
    };

    public async Task<WordPressWxrImportReport> RunAsync(
        WordPressWxrImportOptions options,
        CancellationToken cancellationToken = default)
    {
        var document = WordPressWxrParser.Parse(options.XmlPath);
        var siteKey = options.SiteKey.Trim().ToLowerInvariant();
        if (options.PreviewNewSite && !options.DryRun)
            throw new InvalidOperationException("Previewing an unregistered website requires a dry run.");

        var site = await db.Websites.AsNoTracking()
            .Where(website => website.Slug == siteKey)
            .Select(website => new { website.Id, website.DefaultLanguageCode, website.IsActive })
            .SingleOrDefaultAsync(cancellationToken);
        var preview = site is null && options.PreviewNewSite;
        if (!preview && site?.IsActive != true)
            throw new InvalidOperationException(
                $"Active website with site key '{options.SiteKey}' was not found. Register it first (register-site).");
        site ??= new { Id = 0L, DefaultLanguageCode = "tr", IsActive = false };

        var report = new WordPressWxrImportReport
        {
            XmlPath = options.XmlPath,
            SiteKey = siteKey,
            WebsiteId = site.Id,
            DryRun = options.DryRun
        };
        if (preview)
            report.Warnings.Add("This is a preview for an unregistered website. Website ID 0 is a placeholder.");

        // ------------------------------------------------------------------
        // 1. Classify items.
        // ------------------------------------------------------------------
        var contentItems = new List<WxrItem>();
        var attachments = new List<WxrItem>();
        foreach (var item in document.Items)
        {
            var key = $"{item.PostType}:{item.Status}";
            report.SourceCounts.TryGetValue(key, out var count);
            report.SourceCounts[key] = count + 1;

            if (item.PostType == "attachment")
            {
                attachments.Add(item);
                report.Media.AttachmentRecords++;
            }
            else if (item.PostType is "post" or "page")
            {
                contentItems.Add(item);
            }
            else
            {
                report.SkippedTypes.TryGetValue(item.PostType, out var skipped);
                report.SkippedTypes[item.PostType] = skipped + 1;
            }
        }

        report.Unmapped.Add("Authors (dc:creator): the AutoPress content schema has no author field; source authorship is not mapped.");
        report.Unmapped.Add("Comments: only the public display name is kept; wp:comment_author_email and wp:comment_author_IP are never stored. Comments nested under pages/attachments are reported, not imported (comments bind to posts).");
        report.Unmapped.Add("post_format, nav_menu, amp_validation_error and wp_theme term domains are ignored; only category and post_tag terms are mapped.");
        report.Unmapped.Add("Per-item plugin meta (oEmbed caches, post_views_count, _wp_page_template, Visual Composer, content scores, blogger_* import meta) is not mapped.");
        report.Unmapped.Add("Attachment 'link' pages (e.g. /parent/attachment-name/) are not preserved; attachments become media records only.");
        report.Unmapped.Add("Post/page excerpt maps to SubtitleTr (posts) or SEO description (pages); the schema has no separate excerpt field.");

        // A real import runs as one database transaction (on relational providers) so
        // a failure at any step rolls back cleanly instead of leaving partial content.
        await using IDbContextTransaction? writeTransaction =
            !options.DryRun && db.Database.IsRelational()
                ? await db.Database.BeginTransactionAsync(cancellationToken)
                : null;

        // ------------------------------------------------------------------
        // 2. Site language row (required by SEO metadata foreign key).
        // ------------------------------------------------------------------
        var languageCode = string.IsNullOrWhiteSpace(site.DefaultLanguageCode) ? "tr" : site.DefaultLanguageCode;
        var language = await db.Languages
            .Where(entry => entry.LanguageCode == languageCode)
            .SingleOrDefaultAsync(cancellationToken);
        if (language is null)
        {
            if (options.DryRun)
            {
                report.Warnings.Add($"Language '{languageCode}' does not exist yet; a real import would create it before writing SEO metadata.");
            }
            else
            {
                language = new LanguageEntity
                {
                    LanguageCode = languageCode,
                    Name = languageCode,
                    LanguageName = languageCode.Equals("tr", StringComparison.Ordinal) ? "Türkçe" : languageCode,
                    Enabled = true,
                    Priority = 1,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                db.Languages.Add(language);
                report.Planned.LanguagesCreated++;
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        // ------------------------------------------------------------------
        // 3. Existing site rows for idempotent upserts and slug claiming.
        // ------------------------------------------------------------------
        var existingPosts = await db.Posts
            .Where(post => post.WebsiteId == site.Id)
            .Include(post => post.Categories)
            .Include(post => post.Tags)
            .ToListAsync(cancellationToken);
        var existingPages = await db.Pages.Where(page => page.WebsiteId == site.Id).ToListAsync(cancellationToken);
        var existingMedia = await db.MediaFiles.Where(media => media.WebsiteId == site.Id).ToListAsync(cancellationToken);
        var existingCategories = await db.Categories.Where(category => category.WebsiteId == site.Id).ToListAsync(cancellationToken);
        var existingTags = await db.Tags.Where(tag => tag.WebsiteId == site.Id).ToListAsync(cancellationToken);

        var postByWpId = existingPosts
            .Where(post => post.WordPressId.HasValue)
            .ToDictionary(post => post.WordPressId!.Value, post => post);
        var pageByWpId = existingPages
            .Where(page => page.WordPressId.HasValue)
            .ToDictionary(page => page.WordPressId!.Value, page => page);

        // Posts and pages share one URL namespace on the frontend, so slug
        // claims are validated across both tables and reserved routes. Slugs of
        // records that do not belong to this import can never be stolen.
        var slugOwner = new Dictionary<string, string>(StringComparer.Ordinal);
        void Claim(string slug, string owner) => slugOwner[slug] = owner;
        bool IsFree(string slug) => !slugOwner.ContainsKey(slug);

        var importedWpIds = contentItems.Select(item => item.WordPressId).ToHashSet();
        foreach (var post in existingPosts.Where(post => post.WordPressId is null || !importedWpIds.Contains(post.WordPressId.Value)))
        {
            Claim(post.Slug, $"db:post:{post.Id}");
        }

        foreach (var page in existingPages.Where(existing => existing.WordPressId is null || !importedWpIds.Contains(existing.WordPressId.Value)))
        {
            Claim(page.Slug, $"db:page:{page.Id}");
        }

        // ------------------------------------------------------------------
        // 4. Media plan (attachments).
        // ------------------------------------------------------------------
        var mediaByWpId = new Dictionary<long, MediaFileEntity>();
        var mediaByAttachedFile = new Dictionary<string, MediaFileEntity>(StringComparer.Ordinal);
        var usedStoragePaths = existingMedia
            .Where(media => media.WordPressId is null || attachments.All(attachment => attachment.WordPressId != media.WordPressId.Value))
            .Select(media => media.StoragePath)
            .ToHashSet(StringComparer.Ordinal);
        var legacyDependency = false;

        foreach (var attachment in attachments)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var attachedFile = CleanAttachedFile(attachment.MetaValue("_wp_attached_file"));
            var originalUrl = FirstNonEmpty(attachment.AttachmentUrl);

            var entity = attachment.WordPressId != 0
                ? existingMedia.FirstOrDefault(media => media.WordPressId == attachment.WordPressId)
                : null;

            if (entity is null)
            {
                entity = new MediaFileEntity
                {
                    WebsiteId = site.Id,
                    WordPressId = attachment.WordPressId == 0 ? null : attachment.WordPressId,
                    FileName = "attachment",
                    StoragePath = string.Empty,
                    PublicUrl = string.Empty,
                    ContentType = "application/octet-stream",
                    CreatedAt = attachment.PublishedAtUtc ?? DateTimeOffset.UtcNow
                };
                if (!options.DryRun)
                {
                    db.MediaFiles.Add(entity);
                }

                report.Planned.MediaCreated++;
            }
            else
            {
                report.Planned.MediaUpdated++;
            }

            entity.FileName = Truncate(Path.GetFileName(attachedFile.Length > 0 ? attachedFile : originalUrl ?? "attachment"), 255);
            entity.ContentType = Truncate(GuessContentType(attachedFile, originalUrl), 255);

            var hasLocalFile = attachedFile.Length > 0
                && options.UploadsSourceDir is not null
                && File.Exists(Path.Combine(options.UploadsSourceDir, attachedFile.Replace('/', Path.DirectorySeparatorChar)));

            if (hasLocalFile && options.MediaTargetDir is not null)
            {
                var relativeForSite = $"{siteKey}/{attachedFile}";
                var publicPath = CombineUrl(options.MediaRequestPath, relativeForSite);
                entity.StoragePath = UsedStoragePath(publicPath, usedStoragePaths);
                entity.PublicUrl = publicPath;
                entity.Size = new FileInfo(Path.Combine(options.UploadsSourceDir!, attachedFile.Replace('/', Path.DirectorySeparatorChar))).Length;
                report.Media.FilesFoundLocally++;
                if (!options.DryRun)
                {
                    var targetPath = Path.Combine(options.MediaTargetDir, relativeForSite);
                    if (!File.Exists(targetPath))
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
                        File.Copy(Path.Combine(options.UploadsSourceDir!, attachedFile.Replace('/', Path.DirectorySeparatorChar)), targetPath);
                    }
                }
            }
            else if (!string.IsNullOrWhiteSpace(originalUrl))
            {
                // Preserve the original media path; serving it still depends on the
                // legacy host until the files are migrated (reported below).
                entity.StoragePath = UsedStoragePath(originalUrl, usedStoragePaths);
                entity.PublicUrl = originalUrl;
                legacyDependency = true;
                report.Media.FilesMissingLocally++;
                if (report.Media.MissingFileSamples.Count < 50)
                {
                    report.Media.MissingFileSamples.Add(attachedFile.Length > 0 ? attachedFile : originalUrl);
                }
            }
            else
            {
                report.Warnings.Add($"Attachment {attachment.WordPressId} has neither an attachment URL nor a local file; it cannot be mapped to media.");
                continue;
            }

            mediaByWpId[attachment.WordPressId] = entity;
            if (attachedFile.Length > 0)
            {
                mediaByAttachedFile[attachedFile] = entity;
            }
        }

        report.Media.LegacyHostingDependency = legacyDependency;

        // ------------------------------------------------------------------
        // 5. Term plans (categories with parent slugs, then tags).
        // ------------------------------------------------------------------
        var categoryBySlug = new Dictionary<string, CategoryEntity>(StringComparer.Ordinal);
        var categoryParents = new List<(CategoryEntity Category, string? ParentSlug)>();
        foreach (var term in document.Categories)
        {
            var slug = SlugifyTerm(term.Slug, term.Name);
            var category = existingCategories.FirstOrDefault(existing => existing.WordPressId == term.TermId);
            if (category is null)
            {
                category = new CategoryEntity
                {
                    WebsiteId = site.Id,
                    WordPressId = term.TermId,
                    Slug = slug,
                    TitleTr = Truncate(DecodeText(term.Name), 255),
                    ContentTr = Truncate(StripHtml(term.Description), 1000)
                };
                if (!options.DryRun)
                {
                    db.Categories.Add(category);
                }

                report.Planned.CategoriesCreated++;
            }
            else
            {
                if (!options.DryRun)
                {
                    category.TitleTr = Truncate(DecodeText(term.Name), 255);
                    category.ContentTr = Truncate(StripHtml(term.Description), 1000);
                    category.Slug = slug;
                }

                report.Planned.CategoriesUpdated++;
            }

            if (slug.Length > 0)
            {
                categoryBySlug[slug] = category;
            }

            categoryParents.Add((category, term.ParentSlug));
        }

        var tagBySlug = new Dictionary<string, TagEntity>(StringComparer.Ordinal);
        foreach (var term in document.Tags)
        {
            var slug = SlugifyTerm(term.Slug, term.Name);
            var tag = existingTags.FirstOrDefault(existing => existing.WordPressId == term.TermId);
            if (tag is null)
            {
                tag = new TagEntity
                {
                    WebsiteId = site.Id,
                    WordPressId = term.TermId,
                    Name = Truncate(DecodeText(term.Name), 255),
                    Slug = slug,
                    Description = Truncate(StripHtml(term.Description), 1000)
                };
                if (!options.DryRun)
                {
                    db.Tags.Add(tag);
                }

                report.Planned.TagsCreated++;
            }
            else
            {
                if (!options.DryRun)
                {
                    tag.Name = Truncate(DecodeText(term.Name), 255);
                    tag.Description = Truncate(StripHtml(term.Description), 1000);
                }

                report.Planned.TagsUpdated++;
            }

            if (slug.Length > 0)
            {
                tagBySlug[slug] = tag;
            }
        }

        // Existing import-owned records keep their stored slug across runs.
        foreach (var item in contentItems)
        {
            if (item.PostType == "post" && postByWpId.TryGetValue(item.WordPressId, out var known))
            {
                Claim(known.Slug, $"self:{item.PostType}:{item.WordPressId}");
            }
            else if (item.PostType == "page" && pageByWpId.TryGetValue(item.WordPressId, out var knownPage))
            {
                Claim(knownPage.Slug, $"self:{item.PostType}:{item.WordPressId}");
            }
        }

        // ------------------------------------------------------------------
        // 6. Content plan: status mapping, URL claiming, field mapping.
        // ------------------------------------------------------------------
        var statusMaps = new Dictionary<string, WxrStatusMapping>(StringComparer.Ordinal);
        void MapStatus(string source, string target, string? rule)
        {
            if (!statusMaps.TryGetValue(source, out var entry))
            {
                entry = new WxrStatusMapping { SourceStatus = source, TargetStatus = target, Rule = rule };
                statusMaps[source] = entry;
                report.StatusMappings.Add(entry);
            }

            entry.Count++;
        }

        // Deterministic claim order: public pages first (WordPress resolves a
        // post/page permalink conflict to the page), then public posts by date,
        // then the non-public items.
        var plan = new List<PlanEntry>();
        var referencedUploadPaths = new SortedSet<string>(StringComparer.Ordinal);

        var orderedContent = contentItems
            .OrderByDescending(item => item.Status == "publish")
            .ThenBy(item => item.PostType == "page" ? 0 : 1)
            .ThenBy(item => item.PublishedAtUtc ?? DateTimeOffset.MaxValue)
            .ThenBy(item => item.WordPressId)
            .ToList();

        foreach (var item in orderedContent)
        {
            var originalPath = OriginalPathOf(item) ?? $"/{(item.Slug.Trim('/').Length > 0 ? item.Slug : $"{item.PostType}-{item.WordPressId}").ToLowerInvariant()}/";
            var baseSlug = DeriveSlug(item);
            var status = MapWpStatus(item, MapStatus, report);

            string slug;
            var existingPost = item.PostType == "post" ? postByWpId.GetValueOrDefault(item.WordPressId) : null;
            var existingPage = item.PostType == "page" ? pageByWpId.GetValueOrDefault(item.WordPressId) : null;
            var existingSlug = existingPost?.Slug ?? existingPage?.Slug;

            if (existingSlug is not null)
            {
                slug = existingSlug;
                if (!string.Equals(baseSlug, slug, StringComparison.Ordinal))
                {
                    report.Warnings.Add(
                        $"{item.PostType} {item.WordPressId} source path '{baseSlug}' differs from stored slug '{slug}'; the stored slug is kept.");
                }
            }
            else
            {
                var normalized = NormalizeSlug(baseSlug);
                var candidate = EnsureNotReserved(normalized, item, report);
                var suffix = 1;
                while (!IsFree(candidate))
                {
                    suffix++;
                    candidate = EnsureNotReserved($"{NormalizeSlug(baseSlug)}-{suffix}", item, report);
                }

                slug = candidate;
                if (suffix > 1)
                {
                    var owner = slugOwner.GetValueOrDefault(originalPath.Trim('/').ToLowerInvariant()) ?? "reserved-route";
                    report.UrlConflicts.Add(new WxrUrlConflict
                    {
                        WordPressId = item.WordPressId,
                        PostType = item.PostType,
                        Title = ShortTitle(item.Title),
                        OriginalPath = originalPath,
                        FinalPath = $"/{slug}/",
                        OwnerOfOriginal = owner,
                        Action = "Slug suffix applied to keep the shared post/page URL namespace unique."
                    });
                }
            }

            Claim(slug, $"self:{item.PostType}:{item.WordPressId}");

            var entry = new PlanEntry
            {
                Item = item,
                Slug = slug,
                OriginalPath = originalPath,
                FinalPath = $"/{slug}/",
                Status = status,
                IsNew = existingSlug is null,
                Title = NullIfEmpty(Truncate(DecodeText(item.Title), 1000)),
                Excerpt = NullIfEmpty(Truncate(StripHtml(WebUtility.HtmlDecode(item.Excerpt)), 1000)),
                SeoTitle = NullIfEmpty(FirstMeta(item, "rank_math_title", "_yoast_wpseo_title", "_aioseop_title")),
                SeoDescription = NullIfEmpty(FirstMeta(item, "rank_math_description", "_yoast_wpseo_metadesc", "_aioseop_description")),
                Robots = ResolveRobots(item)
            };

            var thumbnailId = long.TryParse(item.MetaValue("_thumbnail_id"), out var parsedThumb) ? parsedThumb : 0;
            if (thumbnailId != 0)
            {
                entry.ThumbnailWordPressId = thumbnailId;
            }

            var ogImage = FirstMeta(item, "rank_math_og_content_image");
            if (!string.IsNullOrWhiteSpace(ogImage))
            {
                entry.OgImageUploadsPath = UploadsRelativePath(ogImage);
            }

            if (entry.SeoTitle is not null)
            {
                report.Seo.TitlesMapped++;
            }

            var descriptionForCount = entry.SeoDescription ?? (item.PostType == "page" ? entry.Excerpt : null);
            if (descriptionForCount is not null)
            {
                report.Seo.DescriptionsMapped++;
            }

            if (entry.Robots is not null)
            {
                report.Seo.RobotsMapped++;
            }

            if (entry.OgImageUploadsPath is not null && mediaByAttachedFile.ContainsKey(entry.OgImageUploadsPath))
            {
                report.Seo.OgImagesMapped++;
            }

            if (existingSlug is null)
            {
                if (item.PostType == "post")
                {
                    report.Planned.PostsCreated++;
                }
                else
                {
                    report.Planned.PagesCreated++;
                }
            }
            else if (item.PostType == "post")
            {
                report.Planned.PostsUpdated++;
            }
            else
            {
                report.Planned.PagesUpdated++;
            }

            if (string.IsNullOrWhiteSpace(entry.Title))
            {
                report.Warnings.Add($"{item.PostType} {item.WordPressId} has an empty title; it was imported without a title.");
            }

            if (status != PostStatus.Published)
            {
                report.NonPublicItems.Add(new WxrNonPublicItem
                {
                    WordPressId = item.WordPressId,
                    PostType = item.PostType,
                    Title = entry.Title,
                    Slug = slug,
                    TargetStatus = status.ToString(),
                    OriginalStatus = item.Status,
                    PublishedAt = item.PublishedAtUtc
                });
            }

            foreach (Match match in UploadsPathRegex().Matches(item.ContentHtml))
            {
                referencedUploadPaths.Add(match.Groups[1].Value);
            }

            plan.Add(entry);
        }

        foreach (var path in referencedUploadPaths)
        {
            report.Media.ContentUploadPathsReferenced++;
            if (!mediaByAttachedFile.ContainsKey(path))
            {
                report.Media.ContentUploadPathsUnresolved++;
                if (report.Media.UnresolvedContentSamples.Count < 50)
                {
                    report.Media.UnresolvedContentSamples.Add(path);
                }
            }
            else if (report.Media.FilesMissingLocally > 0 && report.Media.LegacyHostingDependency)
            {
                report.Media.ContentUploadPathsLegacyHosted++;
            }
        }

        // ------------------------------------------------------------------
        // 7. Comment plan: counts by status/type, status mapping, orphaned
        // replies. Comments are nested inside their item in the export.
        // ------------------------------------------------------------------
        var planByWordPressId = plan.ToDictionary(entry => entry.Item.WordPressId);
        var importableCommentIds = new HashSet<long>();
        var commentPlans = new List<(WxrItem Item, WxrComment Source, CommentStatus Status)>();

        foreach (var item in document.Items)
        {
            if (item.Comments.Count == 0)
            {
                continue;
            }

            var parentPublished = item.PostType == "post" &&
                                  planByWordPressId.TryGetValue(item.WordPressId, out var parentEntry) &&
                                  parentEntry.Status == PostStatus.Published;

            foreach (var source in item.Comments)
            {
                var statusKey = string.IsNullOrWhiteSpace(source.Approved) ? "(empty)" : source.Approved;
                report.Comments.SourceByStatus.TryGetValue(statusKey, out var statusCount);
                report.Comments.SourceByStatus[statusKey] = statusCount + 1;
                report.Comments.SourceByType.TryGetValue(source.Type, out var typeCount);
                report.Comments.SourceByType[source.Type] = typeCount + 1;
                report.Comments.SourceByParentType.TryGetValue(item.PostType, out var parentCount);
                report.Comments.SourceByParentType[item.PostType] = parentCount + 1;

                if (item.PostType != "post")
                {
                    // Comments bind to posts; page/attachment/skipped-type comments are only reported.
                    report.Comments.NotImportedUnsupportedParent++;
                    continue;
                }

                if (source.CommentId <= 0)
                {
                    report.Warnings.Add($"Post {item.WordPressId} has a comment without wp:comment_id; it cannot be imported idempotently and was skipped.");
                    continue;
                }

                importableCommentIds.Add(source.CommentId);
                var status = MapCommentStatus(source.Approved);

                if (string.IsNullOrWhiteSpace(DecodeText(source.AuthorName)))
                {
                    report.Comments.MissingAuthorNames++;
                }

                if (!string.Equals(source.Type, "comment", StringComparison.OrdinalIgnoreCase))
                {
                    report.Comments.PingbacksTrackbacksStored++;
                }

                if (status == CommentStatus.Approved &&
                    string.Equals(source.Type, "comment", StringComparison.OrdinalIgnoreCase) &&
                    parentPublished)
                {
                    report.Comments.PubliclyVisible++;
                }

                commentPlans.Add((item, source, status));
            }
        }

        // Orphan detection first needs the full source index of importable ids.
        foreach (var (item, source, _) in commentPlans)
        {
            if (source.ParentCommentId > 0 &&
                source.ParentCommentId != source.CommentId &&
                !importableCommentIds.Contains(source.ParentCommentId))
            {
                report.Comments.OrphanedReplies.Add(new WxrOrphanedReply
                {
                    CommentWordPressId = source.CommentId,
                    ParentWordPressId = source.ParentCommentId,
                    PostWordPressId = item.WordPressId
                });
            }
        }

        if (options.DryRun)
        {
            // Dry runs report the plan; real runs overwrite these with actual writes.
            report.Comments.ImportedCreated = commentPlans.Count;
        }

        if (!options.DryRun)
        {
            await db.SaveChangesAsync(cancellationToken); // categories, tags, media (+language already flushed)

            foreach (var (category, parentSlug) in categoryParents)
            {
                if (parentSlug is null)
                {
                    category.ParentId = null;
                    continue;
                }

                if (categoryBySlug.TryGetValue(SlugifyTerm(parentSlug, parentSlug), out var parent) && !ReferenceEquals(parent, category))
                {
                    category.ParentId = parent.Id;
                }
                else
                {
                    category.ParentId = null;
                }
            }

            var unparented = categoryParents.Count(entry => entry.ParentSlug is not null && entry.Category.ParentId is null);
            if (unparented > 0)
            {
                report.Warnings.Add($"{unparented} category parent slug(s) were not found; those categories were left without a parent.");
            }

            // Content upserts.
            foreach (var entry in plan)
            {
                var item = entry.Item;

                if (entry.ThumbnailWordPressId is { } thumbId)
                {
                    entry.Featured = mediaByWpId.GetValueOrDefault(thumbId);
                    if (entry.Featured is null)
                    {
                        report.Media.BrokenFeaturedReferences++;
                    }
                }

                if (entry.OgImageUploadsPath is not null)
                {
                    entry.OgImage = mediaByAttachedFile.GetValueOrDefault(entry.OgImageUploadsPath);
                }

                if (item.PostType == "post")
                {
                    var post = postByWpId.GetValueOrDefault(item.WordPressId);
                    if (post is null)
                    {
                        post = new PostEntity
                        {
                            WebsiteId = site.Id,
                            WordPressId = item.WordPressId,
                            PostType = "post",
                            Slug = entry.Slug,
                            CreatedAt = item.PublishedAtUtc ?? item.ModifiedAtUtc ?? DateTimeOffset.UtcNow
                        };
                        db.Posts.Add(post);
                        postByWpId[item.WordPressId] = post;
                        report.Written.PostsCreated++;
                    }
                    else
                    {
                        report.Written.PostsUpdated++;
                    }

                    post.TitleTr = entry.Title;
                    post.SubtitleTr = entry.Excerpt;
                    post.ContentTr = item.ContentHtml;
                    post.Status = entry.Status;
                    post.PublishedAt = item.PublishedAtUtc;
                    post.UpdatedAt = item.ModifiedAtUtc;
                    post.FeaturedImageId = entry.Featured?.Id;

                    // Taxonomy links are diffed (drop stale, add missing) so re-imports
                    // never duplicate post_categories/post_tags rows.
                    var desiredCategoryIds = new HashSet<long>();
                    foreach (var categorySlug in item.CategorySlugs.Distinct(StringComparer.Ordinal))
                    {
                        if (categoryBySlug.TryGetValue(categorySlug, out var category) && category.Id > 0)
                        {
                            desiredCategoryIds.Add(category.Id);
                        }
                    }

                    foreach (var link in post.Categories
                                 .Where(link => !desiredCategoryIds.Contains(link.CategoryId))
                                 .ToList())
                    {
                        post.Categories.Remove(link);
                    }

                    var linkedCategoryIds = post.Categories.Select(link => link.CategoryId).ToHashSet();
                    foreach (var categoryId in desiredCategoryIds)
                    {
                        if (!linkedCategoryIds.Contains(categoryId))
                        {
                            post.Categories.Add(new PostCategoryEntity { CategoryId = categoryId });
                        }
                    }

                    var desiredTagIds = new HashSet<long>();
                    foreach (var tagSlug in item.TagSlugs.Distinct(StringComparer.Ordinal))
                    {
                        if (tagBySlug.TryGetValue(tagSlug, out var tag) && tag.Id > 0)
                        {
                            desiredTagIds.Add(tag.Id);
                        }
                    }

                    foreach (var link in post.Tags
                                 .Where(link => !desiredTagIds.Contains(link.TagId))
                                 .ToList())
                    {
                        post.Tags.Remove(link);
                    }

                    var linkedTagIds = post.Tags.Select(link => link.TagId).ToHashSet();
                    foreach (var tagId in desiredTagIds)
                    {
                        if (!linkedTagIds.Contains(tagId))
                        {
                            post.Tags.Add(new PostTagEntity { TagId = tagId });
                        }
                    }
                }
                else
                {
                    var page = pageByWpId.GetValueOrDefault(item.WordPressId);
                    if (page is null)
                    {
                        page = new PageEntity
                        {
                            WebsiteId = site.Id,
                            WordPressId = item.WordPressId,
                            Slug = entry.Slug,
                            CreatedAt = item.PublishedAtUtc ?? item.ModifiedAtUtc ?? DateTimeOffset.UtcNow
                        };
                        db.Pages.Add(page);
                        pageByWpId[item.WordPressId] = page;
                        report.Written.PagesCreated++;
                    }
                    else
                    {
                        report.Written.PagesUpdated++;
                    }

                    page.TitleTr = entry.Title;
                    page.ContentTr = item.ContentHtml;
                    page.Status = entry.Status;
                    page.PublishedAt = item.PublishedAtUtc;
                    page.UpdatedAt = item.ModifiedAtUtc;
                    page.FeaturedImageId = entry.Featured?.Id;
                }
            }

            await db.SaveChangesAsync(cancellationToken);

            // Database-generated ids exist only after the save; capture them now
            // (relational providers do not materialize keys at Add time).
            foreach (var entry in plan)
            {
                entry.PostOrPageId = entry.Item.PostType == "post"
                    ? postByWpId[entry.Item.WordPressId].Id
                    : pageByWpId[entry.Item.WordPressId].Id;
            }

            // Post ids exist now; resolve the SEO metadata upserts.
            if (language is not null)
            {
                var seoRows = (await db.SeoMetadata
                        .Where(metadata => metadata.WebsiteId == site.Id && metadata.LanguageId == language.Id)
                        .ToListAsync(cancellationToken))
                    .ToDictionary(metadata => $"{metadata.EntityType}:{metadata.EntityId}", StringComparer.Ordinal);

                foreach (var entry in plan)
                {
                    if (entry.PostOrPageId is null || entry.PostOrPageId <= 0)
                    {
                        continue;
                    }

                    if (entry.SeoTitle is null && entry.SeoDescription is null && entry.Robots is null && entry.OgImage is null)
                    {
                        continue;
                    }

                    var key = $"{entry.Item.PostType}:{entry.PostOrPageId.Value}";
                    SeoMetadataEntity seoEntity;
                    if (seoRows.TryGetValue(key, out var existingSeo))
                    {
                        seoEntity = existingSeo;
                        report.Written.SeoUpdated++;
                    }
                    else
                    {
                        seoEntity = new SeoMetadataEntity
                        {
                            WebsiteId = site.Id,
                            EntityType = entry.Item.PostType,
                            EntityId = entry.PostOrPageId.Value,
                            LanguageId = language.Id,
                            CreatedAt = DateTimeOffset.UtcNow
                        };
                        db.SeoMetadata.Add(seoEntity);
                        seoRows[key] = seoEntity;
                        report.Written.SeoCreated++;
                    }

                    if (entry.SeoTitle is not null)
                    {
                        seoEntity.Title = Truncate(DecodeText(entry.SeoTitle), 300);
                    }

                    var description = entry.SeoDescription ?? (entry.Item.PostType == "page" ? entry.Excerpt : null);
                    if (description is not null)
                    {
                        seoEntity.Description = Truncate(DecodeText(description), 500);
                    }

                    if (entry.Robots is not null)
                    {
                        seoEntity.Robots = Truncate(entry.Robots, 128);
                    }

                    if (entry.OgImage is { Id: > 0 })
                    {
                        seoEntity.ImageMediaFileId = entry.OgImage.Id;
                    }
                }

                await db.SaveChangesAsync(cancellationToken);
            }

            // ------------------------------------------------------------------
            // 8. Comment upserts keyed by (site, wp:comment_id). Reply links are
            // rebuilt after the rows exist (database-generated ids are only
            // valid after SaveChanges on relational providers).
            // ------------------------------------------------------------------
            var existingComments = await db.Comments
                .Where(comment => comment.WebsiteId == site.Id)
                .ToListAsync(cancellationToken);
            var commentByWpId = existingComments
                .Where(comment => comment.WordPressId.HasValue)
                .ToDictionary(comment => comment.WordPressId!.Value, comment => comment);

            var writtenComments = new List<(CommentEntity Entity, WxrComment Source)>();
            foreach (var (commentItem, source, status) in commentPlans)
            {
                var post = postByWpId[commentItem.WordPressId];

                var authorName = Truncate(DecodeText(source.AuthorName), 255);
                if (string.IsNullOrWhiteSpace(authorName))
                {
                    authorName = "Anonim";
                }

                var entity = commentByWpId.GetValueOrDefault(source.CommentId);
                if (entity is null)
                {
                    entity = new CommentEntity
                    {
                        WebsiteId = site.Id,
                        WordPressId = source.CommentId,
                        PostId = post.Id,
                        AuthorName = authorName,
                        Content = source.Content,
                        CommentType = "comment"
                    };
                    db.Comments.Add(entity);
                    commentByWpId[source.CommentId] = entity;
                    report.Comments.ImportedCreated++;
                }
                else
                {
                    report.Comments.ImportedUpdated++;
                    entity.UpdatedAt = DateTimeOffset.UtcNow;
                }

                entity.PostId = post.Id;
                entity.AuthorName = authorName;
                entity.Content = source.Content;
                entity.Status = status;
                entity.WordPressStatus = Truncate(source.Approved, 64);
                entity.CommentType = Truncate(source.Type, 32);
                entity.CreatedAt = source.DateUtc ?? commentItem.PublishedAtUtc ?? DateTimeOffset.UtcNow;
                writtenComments.Add((entity, source));
            }

            await db.SaveChangesAsync(cancellationToken);

            foreach (var (entity, source) in writtenComments)
            {
                entity.ParentCommentId = source.ParentCommentId > 0 && source.ParentCommentId != source.CommentId
                    ? commentByWpId.GetValueOrDefault(source.ParentCommentId)?.Id
                    : null;
            }

            await db.SaveChangesAsync(cancellationToken);

            report.Planned.PostsCreated = report.Written.PostsCreated;
            report.Planned.PostsUpdated = report.Written.PostsUpdated;
            report.Planned.PagesCreated = report.Written.PagesCreated;
            report.Planned.PagesUpdated = report.Written.PagesUpdated;
            report.Planned.SeoCreated = report.Written.SeoCreated;
            report.Planned.SeoUpdated = report.Written.SeoUpdated;
            report.Written.CategoriesCreated = report.Planned.CategoriesCreated;
            report.Written.CategoriesUpdated = report.Planned.CategoriesUpdated;
            report.Written.TagsCreated = report.Planned.TagsCreated;
            report.Written.TagsUpdated = report.Planned.TagsUpdated;
            report.Written.MediaCreated = report.Planned.MediaCreated;
            report.Written.MediaUpdated = report.Planned.MediaUpdated;
            report.Written.LanguagesCreated = report.Planned.LanguagesCreated;

            if (writeTransaction is not null)
            {
                await writeTransaction.CommitAsync(cancellationToken);
            }
        }

        return report;
    }

    private sealed class PlanEntry
    {
        public required WxrItem Item { get; init; }
        public required string Slug { get; set; }
        public required string OriginalPath { get; init; }
        public required string FinalPath { get; init; }
        public required PostStatus Status { get; init; }
        public required bool IsNew { get; init; }
        public string? Title { get; set; }
        public string? Excerpt { get; set; }
        public string? SeoTitle { get; set; }
        public string? SeoDescription { get; set; }
        public string? Robots { get; set; }
        public long? ThumbnailWordPressId { get; set; }
        public string? OgImageUploadsPath { get; set; }
        public MediaFileEntity? Featured { get; set; }
        public MediaFileEntity? OgImage { get; set; }
        public long? PostOrPageId { get; set; }
    }

    private static PostStatus MapWpStatus(
        WxrItem item,
        Action<string, string, string?> mapStatus,
        WordPressWxrImportReport report)
    {
        if (!string.IsNullOrWhiteSpace(item.Password))
        {
            mapStatus($"{item.Status} (password-protected)", nameof(PostStatus.Draft),
                "Password-protected content has no AutoPress equivalent and is kept non-public.");
            return PostStatus.Draft;
        }

        switch (item.Status)
        {
            case "publish":
                mapStatus("publish", nameof(PostStatus.Published), "Only WordPress 'publish' becomes publicly visible.");
                return PostStatus.Published;
            case "draft":
                mapStatus("draft", nameof(PostStatus.Draft), "Drafts stay non-public.");
                return PostStatus.Draft;
            case "pending":
                mapStatus("pending", nameof(PostStatus.Draft),
                    "Pending review stays non-public; the original status is retained in this report.");
                return PostStatus.Draft;
            case "private":
                mapStatus("private", nameof(PostStatus.Draft), "Private content is never made public by import.");
                return PostStatus.Draft;
            case "future":
                mapStatus("future", nameof(PostStatus.Draft),
                    "Future posts stay Draft (never Scheduled) so the scheduled-post publisher cannot publish them as a side effect of import.");
                return PostStatus.Draft;
            case "auto-draft":
                mapStatus("auto-draft", nameof(PostStatus.Draft), "Auto drafts stay non-public.");
                return PostStatus.Draft;
            case "trash":
                mapStatus("trash", nameof(PostStatus.Archived), "Trashed content is archived, never public.");
                return PostStatus.Archived;
            default:
                mapStatus(item.Status, nameof(PostStatus.Draft),
                    $"Unsupported WordPress status '{item.Status}' mapped to a non-public state; the original status is retained in this report.");
                return PostStatus.Draft;
        }
    }

    /// <summary>
    /// Maps the raw wp:comment_approved value. Anything unrecognized becomes
    /// Pending (non-public); the raw value is always retained on the row.
    /// </summary>
    private static CommentStatus MapCommentStatus(string approved) => approved.Trim().ToLowerInvariant() switch
    {
        "1" => CommentStatus.Approved,
        "spam" => CommentStatus.Spam,
        "trash" or "post-trashed" => CommentStatus.Trash,
        _ => CommentStatus.Pending
    };

    /// <summary>
    /// Derives the import slug. The export link path is authoritative so nested
    /// page permalinks keep their parent path; post_name is the fallback.
    /// </summary>
    private static string DeriveSlug(WxrItem item)
    {
        var fromLink = LinkPath(item);
        if (!string.IsNullOrWhiteSpace(fromLink))
        {
            return fromLink;
        }

        var slug = item.Slug.Trim().Trim('/').ToLowerInvariant();
        return string.IsNullOrWhiteSpace(slug) ? $"{item.PostType}-{item.WordPressId}" : slug;
    }

    private static string? LinkPath(WxrItem item)
    {
        if (Uri.TryCreate(item.Link, UriKind.Absolute, out var uri) && uri.AbsolutePath.Trim('/').Length > 0)
        {
            return uri.AbsolutePath.Trim('/').ToLowerInvariant();
        }

        return null;
    }

    private static string? OriginalPathOf(WxrItem item)
    {
        var path = LinkPath(item);
        return path is null ? null : $"/{path}/";
    }

    private static string EnsureNotReserved(string slug, WxrItem item, WordPressWxrImportReport report)
    {
        var first = slug.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (first is null || !ReservedFirstSegments.Contains(first))
        {
            return slug;
        }

        var renamed = $"{slug}-wp{item.WordPressId}";
        if (!report.UrlConflicts.Any(conflict => conflict.WordPressId == item.WordPressId && conflict.PostType == item.PostType))
        {
            report.UrlConflicts.Add(new WxrUrlConflict
            {
                WordPressId = item.WordPressId,
                PostType = item.PostType,
                Title = ShortTitle(item.Title),
                OriginalPath = $"/{slug}/",
                FinalPath = $"/{renamed}/",
                OwnerOfOriginal = "reserved-route",
                Action = "Reserved frontend route; slug renamed. The frontend route keeps the original path, so no redirect is emitted."
            });
        }

        return renamed;
    }

    private static string UsedStoragePath(string path, HashSet<string> used)
    {
        var candidate = path;
        var suffix = 1;
        while (!used.Add(candidate))
        {
            suffix++;
            candidate = $"{path}#alt{suffix}";
        }

        return candidate;
    }

    private static string? FirstMeta(WxrItem item, params string[] keys)
    {
        foreach (var key in keys)
        {
            var value = item.MetaValue(key);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }

    private static string? FirstNonEmpty(params string?[] values)
        => values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();

    private static string? ResolveRobots(WxrItem item)
    {
        var rank = item.MetaValue("rank_math_robots");
        if (!string.IsNullOrWhiteSpace(rank))
        {
            return rank.Contains("noindex", StringComparison.OrdinalIgnoreCase) ? "noindex,follow" : null;
        }

        if (item.MetaValue("_yoast_wpseo_meta-robots-noindex") == "1")
        {
            return "noindex,follow";
        }

        return null;
    }

    /// <summary>Extracts the wp-content/uploads relative path from a media URL.</summary>
    private static string? UploadsRelativePath(string url)
    {
        var match = UploadsPathRegex().Match(url);
        return match.Success ? match.Groups[1].Value.TrimStart('/') : null;
    }

    private static string CombineUrl(string requestPath, string relative)
        => $"{requestPath.TrimEnd('/')}/{relative.TrimStart('/')}";

    private static string CleanAttachedFile(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var trimmed = value.Trim().TrimStart('/');
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var absolute))
        {
            const string marker = "/wp-content/uploads/";
            var index = absolute.AbsolutePath.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            trimmed = index >= 0
                ? absolute.AbsolutePath[(index + marker.Length)..]
                : Path.GetFileName(absolute.AbsolutePath);
        }

        return trimmed.Replace('\\', '/');
    }

    private static string GuessContentType(string? attachedFile, string? url)
    {
        var path = FirstNonEmpty(attachedFile, url) ?? string.Empty;
        var queryIndex = path.IndexOfAny(['?', '#']);
        if (queryIndex >= 0)
        {
            path = path[..queryIndex];
        }

        var extension = Path.GetExtension(path).ToLowerInvariant();
        return extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".svg" => "image/svg+xml",
            ".pdf" => "application/pdf",
            ".mp3" => "audio/mpeg",
            ".mp4" => "video/mp4",
            ".txt" => "text/plain",
            _ => "application/octet-stream"
        };
    }

    private static string DecodeText(string value) =>
        WhitespaceRegex().Replace(WebUtility.HtmlDecode(StripHtml(value)), " ").Trim();

    private static string StripHtml(string value) =>
        HtmlTagRegex().Replace(value ?? string.Empty, " ");

    private static string ShortTitle(string value)
    {
        var decoded = DecodeText(value);
        return decoded.Length <= 80 ? decoded : decoded[..80];
    }

    private static string NormalizeSlug(string slug)
    {
        var normalized = WhitespaceRegex().Replace(slug.Trim().Trim('/').ToLowerInvariant(), "-");
        if (normalized.Length > 300)
        {
            normalized = normalized[..300].Trim('-');
        }

        return normalized;
    }

    private static string SlugifyTerm(string slug, string name)
    {
        var source = string.IsNullOrWhiteSpace(slug) ? name : slug;
        var normalized = NormalizeSlug(DecodeText(source));
        normalized = TermSlugRegex().Replace(normalized, "-").Trim('-');
        return string.IsNullOrWhiteSpace(normalized) ? "term" : normalized;
    }

    private static string? NullIfEmpty(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value;

    private static string Truncate(string? value, int max)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Length <= max ? value : value[..max].Trim();
    }

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"[^a-z0-9/.-]+")]
    private static partial Regex TermSlugRegex();

    [GeneratedRegex(@"wp-content/uploads/([^""'\s\)\?#&]+)")]
    private static partial Regex UploadsPathRegex();
}
