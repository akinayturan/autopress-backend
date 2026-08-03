using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using AutoPress.Models.Imports;
using AutoPress.Models.Posts;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Services;

public sealed partial class WordPressImportService(HttpClient http, AppDbContext db, WebsiteService websites)
{
    public async Task<WordPressImportResult> ImportAsync(
        Uri baseUri,
        int perPage = 50,
        int? maxPages = null,
        CancellationToken cancellationToken = default)
    {
        http.BaseAddress = baseUri;
        var websiteId = await websites.ResolveIdAsync(null, cancellationToken);

        var importedCategories = await ImportCategoriesAsync(websiteId, perPage, cancellationToken);
        var importedTags = await ImportTagsAsync(websiteId, perPage, cancellationToken);
        var result = new WordPressImportResult
        {
            ImportedCategories = importedCategories,
            ImportedTags = importedTags
        };

        var page = 1;
        while (maxPages is null || page <= maxPages)
        {
            var posts = await GetJsonAsync<List<WpPost>>(
                $"/wp-json/wp/v2/posts?per_page={perPage}&page={page}&_embed=1",
                cancellationToken);

            if (posts.Count == 0)
            {
                break;
            }

            foreach (var wpPost in posts)
            {
                var mediaImported = await UpsertPostAsync(websiteId, wpPost, cancellationToken);
                result = result with
                {
                    ImportedPosts = result.ImportedPosts + 1,
                    ImportedMedia = result.ImportedMedia + mediaImported
                };
            }

            page++;
        }

        return result;
    }

    private async Task<int> ImportCategoriesAsync(long websiteId, int perPage, CancellationToken cancellationToken)
    {
        var imported = 0;
        var page = 1;

        while (true)
        {
            var categories = await GetJsonAsync<List<WpTerm>>(
                $"/wp-json/wp/v2/categories?per_page={perPage}&page={page}",
                cancellationToken);

            if (categories.Count == 0)
            {
                return imported;
            }

            foreach (var item in categories)
            {
                var category = await db.Categories.SingleOrDefaultAsync(x => x.WebsiteId == websiteId && x.WordPressId == item.Id, cancellationToken)
                    ?? new CategoryEntity { WebsiteId = websiteId, WordPressId = item.Id, TitleEn = item.Name, Slug = item.Slug };

                category.TitleEn = item.Name;
                category.Slug = NormalizeSlug(item.Slug);
                category.ContentEn = StripHtml(item.Description);

                if (category.Id == 0)
                {
                    db.Categories.Add(category);
                }

                imported++;
            }

            await db.SaveChangesAsync(cancellationToken);
            page++;
        }
    }

    private async Task<int> ImportTagsAsync(long websiteId, int perPage, CancellationToken cancellationToken)
    {
        var imported = 0;
        var page = 1;

        while (true)
        {
            var tags = await GetJsonAsync<List<WpTerm>>(
                $"/wp-json/wp/v2/tags?per_page={perPage}&page={page}",
                cancellationToken);

            if (tags.Count == 0)
            {
                return imported;
            }

            foreach (var item in tags)
            {
                var tag = await db.Tags.SingleOrDefaultAsync(x => x.WebsiteId == websiteId && x.WordPressId == item.Id, cancellationToken)
                    ?? new TagEntity { WebsiteId = websiteId, WordPressId = item.Id, Name = item.Name, Slug = item.Slug };

                tag.Name = item.Name;
                tag.Slug = NormalizeSlug(item.Slug);
                tag.Description = StripHtml(item.Description);

                if (tag.Id == 0)
                {
                    db.Tags.Add(tag);
                }

                imported++;
            }

            await db.SaveChangesAsync(cancellationToken);
            page++;
        }
    }

    private async Task<int> UpsertPostAsync(long websiteId, WpPost wpPost, CancellationToken cancellationToken)
    {
        var title = TrimTo(Rendered(wpPost.Title), 1_000);
        var content = Rendered(wpPost.Content);
        var titles = SplitTitle(title);
        var contents = SplitContent(content);
        var post = await db.Posts
            .Include(x => x.Categories)
            .Include(x => x.Tags)
            .SingleOrDefaultAsync(x => x.WebsiteId == websiteId && x.WordPressId == wpPost.Id, cancellationToken)
            ?? new PostEntity
            {
                WebsiteId = websiteId,
                WordPressId = wpPost.Id,
                CreatedAt = ToUtc(wpPost.DateGmt) ?? DateTimeOffset.UtcNow,
                PostType = "post",
                Slug = NormalizeSlug(wpPost.Slug),
                TitleEn = titles.En ?? title,
                ContentEn = contents.En ?? content
            };

        post.TitleTr = titles.Tr;
        post.TitleEn = titles.En ?? title;
        post.TitlePt = titles.Pt;
        post.SubtitleTr = contents.SubtitleTr;
        post.SubtitleEn = contents.SubtitleEn;
        post.SubtitlePt = contents.SubtitlePt;
        post.PostType = "post";
        post.Slug = NormalizeSlug(wpPost.Slug);
        post.ContentTr = contents.Tr;
        post.ContentEn = contents.En ?? content;
        post.ContentPt = contents.Pt;
        post.Status = wpPost.Status == "publish" ? PostStatus.Published : PostStatus.Draft;
        post.PublishedAt = ToUtc(wpPost.DateGmt);
        post.UpdatedAt = DateTimeOffset.UtcNow;

        var mediaImported = await UpsertFeaturedMediaAsync(websiteId, post, wpPost, cancellationToken);

        if (post.Id == 0)
        {
            db.Posts.Add(post);
        }

        await SyncCategoriesAsync(websiteId, post, wpPost.Categories, cancellationToken);
        await SyncTagsAsync(websiteId, post, wpPost.Tags, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await UpsertSeoMetadataAsync(
            websiteId,
            post.Id,
            "tr",
            TrimTo(titles.Tr ?? title, 300),
            TrimTo(StripHtml(Rendered(wpPost.Excerpt)), 500),
            cancellationToken);

        return mediaImported;
    }

    private async Task UpsertSeoMetadataAsync(
        long websiteId,
        long postId,
        string languageCode,
        string? title,
        string? description,
        CancellationToken cancellationToken)
    {
        var languageId = await db.Languages
            .Where(language => language.LanguageCode == languageCode)
            .Select(language => language.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (languageId == 0)
        {
            return;
        }

        var metadata = await db.SeoMetadata.SingleOrDefaultAsync(item =>
            item.WebsiteId == websiteId &&
            item.EntityType == "post" &&
            item.EntityId == postId &&
            item.LanguageId == languageId,
            cancellationToken);

        if (metadata is null)
        {
            metadata = new SeoMetadataEntity
            {
                WebsiteId = websiteId,
                EntityType = "post",
                EntityId = postId,
                LanguageId = languageId,
                CreatedAt = DateTimeOffset.UtcNow
            };
            db.SeoMetadata.Add(metadata);
        }

        metadata.Title = title;
        metadata.Description = description;
        metadata.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<int> UpsertFeaturedMediaAsync(long websiteId, PostEntity post, WpPost wpPost, CancellationToken cancellationToken)
    {
        var featured = wpPost.Embedded?.FeaturedMedia?.FirstOrDefault();
        if (featured is null)
        {
            post.FeaturedImageId = null;
            return 0;
        }

        var media = await db.MediaFiles.SingleOrDefaultAsync(x => x.WebsiteId == websiteId && x.WordPressId == featured.Id, cancellationToken)
            ?? new MediaFileEntity
            {
                WebsiteId = websiteId,
                WordPressId = featured.Id,
                FileName = Path.GetFileName(new Uri(featured.SourceUrl).LocalPath),
                StoragePath = featured.SourceUrl,
                PublicUrl = featured.SourceUrl,
                ContentType = featured.MimeType ?? "image/jpeg",
                CreatedAt = ToUtc(featured.Date) ?? DateTimeOffset.UtcNow
            };

        media.FileName = Path.GetFileName(new Uri(featured.SourceUrl).LocalPath);
        media.StoragePath = featured.SourceUrl;
        media.PublicUrl = featured.SourceUrl;
        media.ContentType = featured.MimeType ?? "image/jpeg";
        media.Size = featured.MediaDetails?.FileSize ?? 0;
        media.AltText = TrimTo(string.IsNullOrWhiteSpace(featured.AltText)
            ? post.TitleEn ?? post.TitleTr ?? post.TitlePt ?? post.Slug
            : featured.AltText, 500);

        if (media.Id == 0)
        {
            db.MediaFiles.Add(media);
        }

        post.FeaturedImage = media;
        return 1;
    }

    private async Task SyncCategoriesAsync(long websiteId, PostEntity post, IReadOnlyList<long> wordPressIds, CancellationToken cancellationToken)
    {
        var ids = await db.Categories
            .Where(category => category.WebsiteId == websiteId && category.WordPressId != null && wordPressIds.Contains(category.WordPressId.Value))
            .Select(category => category.Id)
            .ToListAsync(cancellationToken);

        post.Categories.RemoveAll(link => !ids.Contains(link.CategoryId));
        foreach (var id in ids)
        {
            if (post.Categories.All(link => link.CategoryId != id))
            {
                post.Categories.Add(new PostCategoryEntity { CategoryId = id });
            }
        }
    }

    private async Task SyncTagsAsync(long websiteId, PostEntity post, IReadOnlyList<long> wordPressIds, CancellationToken cancellationToken)
    {
        var ids = await db.Tags
            .Where(tag => tag.WebsiteId == websiteId && tag.WordPressId != null && wordPressIds.Contains(tag.WordPressId.Value))
            .Select(tag => tag.Id)
            .ToListAsync(cancellationToken);

        post.Tags.RemoveAll(link => !ids.Contains(link.TagId));
        foreach (var id in ids)
        {
            if (post.Tags.All(link => link.TagId != id))
            {
                post.Tags.Add(new PostTagEntity { TagId = id });
            }
        }
    }

    private async Task<T> GetJsonAsync<T>(string path, CancellationToken cancellationToken)
        where T : new()
    {
        using var response = await http.GetAsync(path, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest || response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return new T();
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken) ?? new T();
    }

    private static string Rendered(WpRendered? rendered) => rendered?.Rendered ?? string.Empty;
    private static string NormalizeSlug(string slug) => slug.Trim().Trim('/').ToLowerInvariant();
    private static string StripHtml(string html) => WhitespaceRegex().Replace(HtmlRegex().Replace(html, " "), " ").Trim();
    private static string TrimTo(string value, int length) => value.Length <= length ? value : value[..length].Trim();
    private static DateTimeOffset? ToUtc(DateTime? value) =>
        value is null ? null : new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc));

    private static LanguageParts SplitTitle(string title)
    {
        var parts = title
            .Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        return new LanguageParts(
            ToTitleCase(parts.ElementAtOrDefault(0) ?? string.Empty, "tr"),
            ToTitleCase(parts.ElementAtOrDefault(1) ?? string.Empty, "en"),
            ToTitleCase(parts.ElementAtOrDefault(2) ?? string.Empty, "pt"));
    }

    private static LanguageParts SplitContent(string content)
    {
        var matches = ContentLanguageRegex().Matches(content);
        if (matches.Count == 0)
        {
        return new LanguageParts(null, null, null);
        }

        string? tr = null;
        string? en = null;
        string? pt = null;
        string? subtitleTr = null;
        string? subtitleEn = null;
        string? subtitlePt = null;

        for (var index = 0; index < matches.Count; index++)
        {
            var match = matches[index];
            var start = match.Index + match.Length;
            var end = index + 1 < matches.Count ? matches[index + 1].Index : content.Length;
            var section = content[start..end].Trim();
            var marker = match.Groups[1].Value;

            if (marker.StartsWith("🇹🇷", StringComparison.Ordinal))
            {
                (subtitleTr, tr) = ExtractSubtitle(section, "tr");
            }
            else if (marker.StartsWith("🇬🇧", StringComparison.Ordinal))
            {
                (subtitleEn, en) = ExtractSubtitle(section, "en");
            }
            else if (marker.StartsWith("🇵🇹", StringComparison.Ordinal))
            {
                (subtitlePt, pt) = ExtractSubtitle(section, "pt");
            }
        }

        return new LanguageParts(tr, en, pt, subtitleTr, subtitleEn, subtitlePt);
    }

    private static (string? Subtitle, string Body) ExtractSubtitle(string content, string locale)
    {
        var normalized = content.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return (null, string.Empty);
        }

        var parts = Regex.Split(normalized, "\\n\\s*\\n", RegexOptions.None, TimeSpan.FromMilliseconds(100));
        var first = parts.FirstOrDefault()?.Trim() ?? string.Empty;
        if (StripHtml(first).Length > 260)
        {
            return (null, normalized);
        }

        var body = parts.Length > 1 ? string.Join("\n\n", parts.Skip(1)).Trim() : string.Empty;
        return (ToTitleCase(first, locale), body);
    }

    private static string ToTitleCase(string value, string locale)
    {
        HashSet<string> smallWords = locale switch
        {
            "en" => ["a", "an", "and", "as", "at", "but", "by", "for", "from", "in", "into", "nor", "of", "on", "or", "the", "to", "with"],
            "pt" => ["a", "as", "e", "em", "o", "os", "um", "uma", "de", "da", "das", "do", "dos", "na", "nas", "no", "nos", "por", "que"],
            _ => []
        };
        var words = WhitespaceRegex().Split(StripHtml(value));
        var output = new List<string>();
        var forceCap = true;

        for (var index = 0; index < words.Length; index++)
        {
            var word = words[index];
            var lower = locale == "tr"
                ? word.Replace('I', 'ı').Replace('İ', 'i').ToLowerInvariant()
                : word.ToLowerInvariant();
            var shouldLower = smallWords.Contains(lower) && !forceCap && index < words.Length - 1;
            var converted = shouldLower ? lower : CapitalizeWord(lower, locale);
            output.Add(converted);
            forceCap = converted.EndsWith(':');
        }

        return TrimTo(string.Join(' ', output), 1_000);
    }

    private static string CapitalizeWord(string word, string locale)
    {
        if (string.IsNullOrWhiteSpace(word))
        {
            return word;
        }

        if (locale == "tr")
        {
            var first = word[0] switch
            {
                'i' => 'İ',
                'ı' => 'I',
                _ => char.ToUpperInvariant(word[0])
            };

            return first + word[1..];
        }

        return char.ToUpperInvariant(word[0]) + word[1..];
    }

    [GeneratedRegex("<.*?>")]
    private static partial Regex HtmlRegex();

    [GeneratedRegex("\\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"(?:<p>\s*)?(🇹🇷\s*Türkçe\s*\||🇬🇧\s*English\s*\||🇵🇹\s*Português\s*\(Brasil\)\s*\|)(?:\s*</p>)?", RegexOptions.IgnoreCase)]
    private static partial Regex ContentLanguageRegex();

    private sealed record LanguageParts(
        string? Tr,
        string? En,
        string? Pt,
        string? SubtitleTr = null,
        string? SubtitleEn = null,
        string? SubtitlePt = null);

    private sealed record WpRendered([property: JsonPropertyName("rendered")] string Rendered);

    private sealed record WpTerm(
        [property: JsonPropertyName("id")] long Id,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("slug")] string Slug,
        [property: JsonPropertyName("description")] string Description);

    private sealed record WpPost
    {
        [JsonPropertyName("id")] public long Id { get; init; }
        [JsonPropertyName("date_gmt")] public DateTime? DateGmt { get; init; }
        [JsonPropertyName("modified_gmt")] public DateTime? ModifiedGmt { get; init; }
        [JsonPropertyName("slug")] public string Slug { get; init; } = string.Empty;
        [JsonPropertyName("status")] public string Status { get; init; } = string.Empty;
        [JsonPropertyName("link")] public string? Link { get; init; }
        [JsonPropertyName("title")] public WpRendered? Title { get; init; }
        [JsonPropertyName("content")] public WpRendered? Content { get; init; }
        [JsonPropertyName("excerpt")] public WpRendered? Excerpt { get; init; }
        [JsonPropertyName("categories")] public IReadOnlyList<long> Categories { get; init; } = [];
        [JsonPropertyName("tags")] public IReadOnlyList<long> Tags { get; init; } = [];
        [JsonPropertyName("_embedded")] public WpEmbedded? Embedded { get; init; }
    }

    private sealed record WpEmbedded([property: JsonPropertyName("wp:featuredmedia")] IReadOnlyList<WpMedia>? FeaturedMedia);

    private sealed record WpMedia
    {
        [JsonPropertyName("id")] public long Id { get; init; }
        [JsonPropertyName("date")] public DateTime? Date { get; init; }
        [JsonPropertyName("source_url")] public string SourceUrl { get; init; } = string.Empty;
        [JsonPropertyName("mime_type")] public string? MimeType { get; init; }
        [JsonPropertyName("alt_text")] public string? AltText { get; init; }
        [JsonPropertyName("media_details")] public WpMediaDetails? MediaDetails { get; init; }
    }

    private sealed record WpMediaDetails([property: JsonPropertyName("filesize")] long? FileSize);
}
