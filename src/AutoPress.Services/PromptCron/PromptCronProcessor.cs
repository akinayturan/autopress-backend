using System.Data;
using System.Text.Json;
using AutoPress.Models.Posts;
using AutoPress.Models.Seo;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AutoPress.Services.PromptCron;

public sealed class PromptCronProcessor(
    AppDbContext db, PromptInputService prompts, PostService posts, SeoMetadataService seo,
    IFileStorage storage, IPromptCronProviders providers, IOptions<PromptCronOptions> options,
    ILogger<PromptCronProcessor> logger)
{
    private const string English = """
        Write an original English Eski Pano editorial article from the supplied topic and brief. Aim for 550–650 body words.
        Return only HTML: one <h1> title, one <p> subtitle, then the article with <p> and <h3> blocks. No attributes or other tags.

        Reader question: infer the single main question a curious reader has about this topic and make the article answer it
        clearly and early, without literally printing the question.

        Angle: commit to one specific, concrete angle, state it in the subtitle, and carry it through the whole piece.
        Do not write a broad survey or a generic nostalgia listicle.

        Title and headings: the <h1> must be a natural, specific human title that names the concrete subject and angle
        (never a generic label such as "Old Times" or "Nostalgia"); the subtitle then sharpens the promise, and headings
        should be evocative and specific rather than formulaic.

        Sources and facts: never fabricate sources, citations, statistics, quotations, studies, archives, or links. Make exact
        claims about dates, places, people, or events only when they are supplied in the brief or are clearly verifiable common
        knowledge; otherwise keep the claim general and honest. Do not invent quotations or expert voices.

        Search data: if the brief includes real search-volume or keyword data, align the framing and wording to it; if it does
        not, do not mention, estimate, or invent any search metrics.

        Build the narrative around concrete period details. Do not translate yet.
        Start directly with <h1> and finish with </p>. Do not include JSON, Markdown fences or inline markup.
        """;

    private const string Metadata = """
        Return one JSON object with exactly slug, seoTitle, seoDescription, seoTitleTr, seoDescriptionTr, seoTitlePt, seoDescriptionPt, imagePrompt, imageAltText as strings.
        Use an English lower-case hyphenated slug (at most 80 characters).
        For English (seoTitle, seoDescription), natural Turkish (seoTitleTr, seoDescriptionTr), and European Portuguese pt-PT (seoTitlePt, seoDescriptionPt):
        every title and description must accurately reflect the article's real subject, angle and promises, and must not mention anything the article does not cover.
        Each description must read naturally and idiomatically in its own language, complement its title without simply repeating it, and stay strictly between 140 and 160 characters.
        Do not reuse the same wording across languages: localize naturally so the three titles and the three descriptions are distinct, faithful and complementary.
        Write an editorial landscape cover prompt faithful to the English story, including the phrases 'no text' and 'no logos'.
        Use period-appropriate details and natural light. Supply accurate English alternative text.
        """;

    private const string Links = """
        You add internal links to an existing Eski Pano article. You receive the article bodies in English (en), Turkish (tr) and European Portuguese (pt), plus a list of verified candidate posts from the same site. Each candidate has an id, slug, titles, categories, tags, and flags hasTr/hasPt showing which language versions exist.
        Choose at most 3 candidate ids that are genuinely relevant and can be linked naturally in the running text. Only use ids from the candidate list. Never choose the same id twice and never link the article to itself.
        For each chosen id, give for each available language (en always; tr only if hasTr; pt only if hasPt) one short anchor phrase copied exactly verbatim from that language's body text (not from a heading). The anchor must exist literally in the body. If no natural phrase exists in a language, omit that language's anchor.
        Do not write HTML or URLs. Return only a JSON array: [{"id": 123, "anchors": {"en": "...", "tr": "...", "pt": "..."}}]. If nothing fits, return [].
        """;

    internal async Task RunAsync(PromptCronRunEntity run, CancellationToken token)
    {
        if (run.PostId is not null)
        {
            await VerifyAsync(run, token);
            return;
        }

        var brief = await prompts.ResolvePromptAsync(run.PromptInputId, token)
            ?? throw new PromptCronProviderException("The stored prompt can no longer be resolved.", false);

        await StageAsync(run, "English", token);
        var english = Read<PromptCronText>(run.EnglishJson);
        if (english is null)
        {
            var text = await providers.WriteAsync(English, PromptCronArticle.Brief(brief.Content, brief.TopicTitle, brief.CategoryName), 6144, token);
            english = PromptCronArticle.Parse(text);
            var recent = await db.Posts.Where(post => post.WebsiteId == run.WebsiteId && post.PostType == "post"
                    && (post.Status == PostStatus.Published || post.Status == PostStatus.Scheduled) && post.ContentEn != null)
                .OrderByDescending(post => post.PublishedAt).Take(100).Select(post => post.ContentEn!).ToListAsync(token);
            if (recent.Any(previous => PromptCronArticle.IsTooSimilar(english.Body, previous)))
                throw new PromptCronProviderException("The English article is too similar to a recent post.", true);

            run.EnglishJson = JsonSerializer.Serialize(english);
            await db.SaveChangesAsync(token);
        }

        await StageAsync(run, "Metadata", token);
        var metadata = Read<PromptCronMetadata>(run.MetadataJson);
        if (metadata is null)
        {
            var text = await providers.WriteAsync(Metadata, PromptCronArticle.HtmlSource(english), 2048, token);
            metadata = PromptCronArticle.Metadata(text);
            run.MetadataJson = JsonSerializer.Serialize(metadata);
            await db.SaveChangesAsync(token);
        }

        await StageAsync(run, "Turkish", token);
        var turkish = Read<PromptCronText>(run.TurkishJson);
        if (turkish is null)
        {
            turkish = await TranslateAsync(english, "natural Turkish (tr-TR)", token);
            run.TurkishJson = JsonSerializer.Serialize(turkish);
            await db.SaveChangesAsync(token);
        }

        await StageAsync(run, "Portuguese", token);
        var portuguese = Read<PromptCronText>(run.PortugueseJson);
        if (portuguese is null)
        {
            portuguese = await TranslateAsync(english, "European Portuguese from Portugal (pt-PT)", token);
            run.PortugueseJson = JsonSerializer.Serialize(portuguese);
            await db.SaveChangesAsync(token);
        }

        if (!english.LinksProcessed)
        {
            await StageAsync(run, "Links", token);
            // Older checkpoints may already contain links without the completion flag.
            if (!PromptCronLinks.HasLinks(english.Body) && !PromptCronLinks.HasLinks(turkish.Body)
                && !PromptCronLinks.HasLinks(portuguese.Body))
            {
                var candidates = await LoadLinkCandidatesAsync(run, metadata, english, brief.TopicTitle, brief.CategoryName, token);
                var selections = await TrySelectLinksAsync(run.Id, english, turkish, portuguese, candidates, token);
                if (selections.Count > 0)
                {
                    var verified = candidates.ToDictionary(candidate => candidate.Id);
                    english = PromptCronLinks.Apply(english, "en", verified, selections, metadata.Slug);
                    turkish = PromptCronLinks.Apply(turkish, "tr", verified, selections, metadata.Slug);
                    portuguese = PromptCronLinks.Apply(portuguese, "pt", verified, selections, metadata.Slug);
                }
            }

            english = english with { LinksProcessed = true };
            run.EnglishJson = JsonSerializer.Serialize(english);
            run.TurkishJson = JsonSerializer.Serialize(turkish);
            run.PortugueseJson = JsonSerializer.Serialize(portuguese);
            await db.SaveChangesAsync(token);
        }

        await StageAsync(run, "Cover", token);
        if (run.Cover is null)
        {
            var cover = await providers.GenerateCoverAsync(metadata.ImagePrompt, token);
            run.Cover = cover.Bytes;
            run.CoverType = cover.ContentType;
            await db.SaveChangesAsync(token);
        }

        await StageAsync(run, "Publishing", token);
        await PublishAsync(run, english, turkish, portuguese, metadata, token);
        if (run.Status != "Scheduled") await VerifyAsync(run, token);
    }

    private async Task<PromptCronText> TranslateAsync(PromptCronText english, string language, CancellationToken token)
    {
        var instruction = $"Translate the supplied English article into {language}. Translate the title, subtitle, headings and every paragraph so they read naturally and idiomatically for a native reader. "
            + "Preserve the source facts, names and block order, and do not add, drop, soften or invent any claim, date, place or quotation. "
            + "The translated title and subtitle must stay faithful to the article and keep the same angle. Return only the same h1, p and h3 HTML structure, without attributes.";
        var text = await providers.WriteAsync(instruction, PromptCronArticle.HtmlSource(english), 6144, token);
        return PromptCronArticle.Parse(text, english);
    }

    private async Task<IReadOnlyList<PromptCronLinkCandidate>> LoadLinkCandidatesAsync(PromptCronRunEntity run,
        PromptCronMetadata metadata, PromptCronText english, string? topicTitle, string? categoryName, CancellationToken token)
    {
        // Only published posts from this website (and never the generated slug) can become link targets.
        var rows = await db.Posts.AsNoTracking()
            .Where(post => post.WebsiteId == run.WebsiteId && post.PostType == "post"
                && post.Status == PostStatus.Published && post.ContentEn != null && post.Slug != metadata.Slug)
            .OrderByDescending(post => post.PublishedAt)
            .Take(800)
            .Select(post => new
            {
                post.Id,
                post.Slug,
                post.TitleEn,
                post.TitleTr,
                post.TitlePt,
                post.PublishedAt,
                HasTr = post.ContentTr != null && post.ContentTr != "",
                HasPt = post.ContentPt != null && post.ContentPt != "",
                Categories = post.Categories.Select(c => new
                {
                    c.Category.Slug, c.Category.TitleEn, c.Category.TitleTr, c.Category.TitlePt
                }).ToList(),
                Tags = post.Tags.Select(t => new { t.Tag.Slug, t.Tag.Name }).ToList()
            })
            .ToListAsync(token);

        var category = await db.PromptInputs.AsNoTracking()
            .Where(item => item.Id == run.PromptInputId)
            .Select(item => new
            {
                Slug = item.Category != null ? item.Category.Slug : null,
                TitleEn = item.Category != null ? item.Category.TitleEn : null,
                TitleTr = item.Category != null ? item.Category.TitleTr : null,
                TitlePt = item.Category != null ? item.Category.TitlePt : null
            })
            .SingleOrDefaultAsync(token);

        var categoryTokens = PromptCronLinks.Tokens($"{categoryName} {category?.Slug} {category?.TitleEn} {category?.TitleTr} {category?.TitlePt}");
        var topicTokens = PromptCronLinks.Tokens($"{topicTitle} {english.Title} {english.Subtitle} {categoryName}");
        topicTokens.UnionWith(categoryTokens);

        var scored = new List<(PromptCronLinkCandidate Candidate, int Score, DateTimeOffset? PublishedAt)>();
        foreach (var row in rows)
        {
            var score = 0;
            if (!string.IsNullOrEmpty(category?.Slug)
                && row.Categories.Any(item => string.Equals(item.Slug, category.Slug, StringComparison.OrdinalIgnoreCase)))
                score += 5;

            var rowCategoryTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in row.Categories)
                rowCategoryTokens.UnionWith(PromptCronLinks.Tokens($"{item.Slug} {item.TitleEn} {item.TitleTr} {item.TitlePt}"));
            score += rowCategoryTokens.Count(categoryTokens.Contains) * 2;

            foreach (var tag in row.Tags)
                if (PromptCronLinks.Tokens($"{tag.Slug} {tag.Name}").Overlaps(topicTokens)) score += 2;

            var titleTokens = PromptCronLinks.Tokens($"{row.TitleEn} {row.TitleTr} {row.TitlePt}");
            score += Math.Min(5, titleTokens.Count(topicTokens.Contains));

            if (score > 0)
                scored.Add((new PromptCronLinkCandidate(row.Id, row.Slug, row.TitleEn, row.TitleTr, row.TitlePt,
                    row.Categories.Select(item => $"{item.Slug} ({item.TitleEn})").ToList(),
                    row.Tags.Select(item => $"{item.Slug} ({item.Name})").ToList(),
                    row.HasTr, row.HasPt), score, row.PublishedAt));
        }

        return scored.OrderByDescending(item => item.Score).ThenByDescending(item => item.PublishedAt)
            .Take(12).Select(item => item.Candidate).ToList();
    }

    private async Task<IReadOnlyList<PromptCronLinkSelection>> TrySelectLinksAsync(Guid runId,
        PromptCronText english, PromptCronText turkish,
        PromptCronText portuguese, IReadOnlyList<PromptCronLinkCandidate> candidates, CancellationToken token)
    {
        if (candidates.Count == 0) return [];

        var payload = JsonSerializer.Serialize(new
        {
            article = new { en = english.Body, tr = turkish.Body, pt = portuguese.Body },
            candidates = candidates.Select(candidate => new
            {
                id = candidate.Id,
                slug = candidate.Slug,
                titleEn = candidate.TitleEn,
                titleTr = candidate.TitleTr,
                titlePt = candidate.TitlePt,
                categories = candidate.Categories,
                tags = candidate.Tags,
                hasTr = candidate.HasTr,
                hasPt = candidate.HasPt
            })
        });
        try
        {
            var text = await providers.WriteAsync(Links, payload, 4096, token);
            return PromptCronLinks.ParseSelections(text);
        }
        catch (Exception exception) when (!token.IsCancellationRequested
            && exception is (PromptCronProviderException { Retryable: true } or HttpRequestException or JsonException))
        {
            logger.LogWarning("Prompt Cron run {RunId} skipped optional internal links after {ErrorType}.",
                runId, exception.GetType().Name);
            return [];
        }
    }

    private async Task PublishAsync(PromptCronRunEntity run, PromptCronText en, PromptCronText tr, PromptCronText pt,
        PromptCronMetadata metadata, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var input = await db.PromptInputs.Include(item => item.PromptPost)
            .SingleAsync(item => item.Id == run.PromptInputId && item.WebsiteId == run.WebsiteId, token);
        if (input.Status != "Planned" || input.PromptPost?.PostId is not null || input.PromptDate != run.PromptDate)
            throw new PromptCronProviderException("The source prompt changed before publishing.", false);

        var (start, end) = PromptCronQueue.Bounds(run.PromptDate);
        var now = DateTimeOffset.UtcNow;
        var publishedCount = await db.Posts.CountAsync(post => post.WebsiteId == run.WebsiteId && post.PostType == "post"
            && post.PublishedAt >= start && post.PublishedAt < end
            && (post.Status == PostStatus.Published || post.Status == PostStatus.Scheduled), token);
        if (publishedCount >= PromptCronQueue.MaxArticlesPerDay)
            throw new PromptCronProviderException("The target date already has the maximum number of articles.", false);

        var publishedAt = input.ScheduledAt?.ToUniversalTime()
            ?? PromptCronQueue.ToUtc(input.PromptDate, input.PromptTime ?? TimeOnly.MinValue);
        if (publishedAt < start || publishedAt >= end)
            throw new PromptCronProviderException("The prompt's publication time is outside the planned calendar date.", false);
        var status = publishedAt > now ? PostStatus.Scheduled : PostStatus.Published;

        var slug = await PromptCronSlug.ResolveAsync(db, run.WebsiteId, metadata.Slug, en.Body, token);
        if (slug != metadata.Slug)
            run.MetadataJson = JsonSerializer.Serialize(metadata with { Slug = slug });

        var extension = run.CoverType switch
        {
            "image/jpeg" => ".jpg", "image/png" => ".png", "image/webp" => ".webp",
            _ => throw new PromptCronProviderException("The saved cover has an unsupported format.", false)
        };
        using var image = new MemoryStream(run.Cover!);
        var stored = await storage.SaveAsync(image, slug + extension, run.CoverType!, publishedAt, token);
        var commitStarted = false;
        try
        {
            var media = new MediaFileEntity
            {
                WebsiteId = run.WebsiteId, FileName = stored.FileName, StoragePath = stored.StoragePath,
                PublicUrl = stored.PublicUrl, ContentType = stored.ContentType, Size = stored.Size,
                AltText = metadata.ImageAltText, CreatedAt = now
            };
            db.MediaFiles.Add(media);
            await db.SaveChangesAsync(token);

            var post = await posts.CreateAsync(new UpsertPostRequest
            {
                WebsiteId = run.WebsiteId, Slug = slug, TitleEn = en.Title, TitleTr = tr.Title, TitlePt = pt.Title,
                SubtitleEn = en.Subtitle, SubtitleTr = tr.Subtitle, SubtitlePt = pt.Subtitle,
                ContentEn = en.Body, ContentTr = tr.Body, ContentPt = pt.Body,
                Status = status, PublishedAt = publishedAt, FeaturedImageId = media.Id,
                CategoryIds = input.CategoryId is { } category ? [category] : []
            }, token);

            var languages = await db.Languages.AsNoTracking()
                .Where(language => language.LanguageCode == "en" || language.LanguageCode == "tr" || language.LanguageCode == "pt")
                .ToDictionaryAsync(language => language.LanguageCode, language => language.Id, token);

            var seoEntries = new (string Code, string? Title, string? Description)[]
            {
                ("en", metadata.SeoTitle, metadata.SeoDescription),
                ("tr", metadata.SeoTitleTr, metadata.SeoDescriptionTr),
                ("pt", metadata.SeoTitlePt, metadata.SeoDescriptionPt)
            };

            foreach (var (code, title, description) in seoEntries)
            {
                if (languages.TryGetValue(code, out var languageId) && !string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(description))
                    await seo.CreateAsync(new UpsertSeoMetadataRequest
                    {
                        WebsiteId = run.WebsiteId, EntityType = "post", EntityId = post.Id, LanguageId = languageId,
                        Title = title, Description = description, ImageMediaFileId = media.Id
                    }, token);
            }

            var publicUrl = options.Value.PublicBaseUrl.TrimEnd('/') + "/" + Uri.EscapeDataString(post.Slug);
            input.Status = status.ToString();
            input.MediaFileId = media.Id;
            input.ImageFilePath = stored.PublicUrl.TrimStart('/');
            input.UpdatedAt = now;
            var link = input.PromptPost ?? new PromptPostEntity { PromptInput = input, WebsiteId = run.WebsiteId, CreatedAt = now };
            link.PostId = post.Id;
            link.Slug = post.Slug;
            link.PostUrl = publicUrl;
            link.PublishedAt = publishedAt;
            link.PublishResult = $"{status} by Prompt Cron.";
            link.UpdatedAt = now;
            if (input.PromptPost is null) db.PromptPosts.Add(link);

            run.PostId = post.Id;
            run.PostUrl = publicUrl;
            run.Cover = null;
            // Future pages intentionally return 404. Complete their run atomically with the post.
            if (status == PostStatus.Scheduled)
                await CompleteAsync(run, status, token);
            else
                await StageAsync(run, "Verifying", token);
            commitStarted = true;
            await transaction.CommitAsync(token);
        }
        catch
        {
            if (!commitStarted)
                await storage.DeleteAsync(stored.StoragePath, CancellationToken.None);
            throw;
        }
    }

    private async Task VerifyAsync(PromptCronRunEntity run, CancellationToken token)
    {
        await StageAsync(run, "Verifying", token);
        if (!await providers.IsPublicAsync(run.PostUrl!, token))
            throw new PromptCronProviderException("The post was saved, but its public page is not reachable yet.", true);

        await CompleteAsync(run, PostStatus.Published, token);
    }

    private async Task CompleteAsync(PromptCronRunEntity run, PostStatus status, CancellationToken token)
    {
        run.Status = status.ToString();
        run.Stage = "Complete";
        run.Error = null;
        run.LeaseId = null;
        run.LeaseUntil = null;
        run.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(token);
    }

    private Task StageAsync(PromptCronRunEntity run, string stage, CancellationToken token)
    {
        run.Stage = stage;
        run.UpdatedAt = DateTimeOffset.UtcNow;
        return db.SaveChangesAsync(token);
    }

    private static T? Read<T>(string? value) => value is null ? default : JsonSerializer.Deserialize<T>(value);
}
