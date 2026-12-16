using AutoPress.Models.Posts;
using AutoPress.Query.Projections;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace AutoPress.Services;

public sealed class PostService(AppDbContext db, WebsiteService websites, SeoMetadataService seoMetadata)
{
    public async Task<IQueryable<PostDto>> ListQueryAsync(
        string? category = null,
        string? tag = null,
        bool publishedOnly = false,
        string? postType = null,
        PostStatus? status = null,
        DateOnly? publishedDate = null,
        bool includeContent = true,
        bool includeTaxonomies = true,
        int? take = null,
        string? search = null,
        string? languageCode = null,
        string? archive = null,
        long? websiteId = null,
        CancellationToken cancellationToken = default)
    {
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        var query = db.Posts.AsNoTracking().Where(post => post.WebsiteId == resolvedWebsiteId);

        if (publishedOnly)
        {
            var now = DateTimeOffset.UtcNow;
            query = query.Where(post =>
                (post.Status == PostStatus.Published ||
                 (post.Status == PostStatus.Scheduled && post.PublishedAt <= now)));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(post => post.Categories.Any(x => x.Category.Slug == NormalizeSlug(category)));
        }

        if (!string.IsNullOrWhiteSpace(tag))
        {
            query = query.Where(post => post.Tags.Any(x => x.Tag.Slug == NormalizeSlug(tag)));
        }

        if (!string.IsNullOrWhiteSpace(postType))
        {
            query = query.Where(post => post.PostType == postType);
        }

        if (status is not null)
        {
            query = query.Where(post => post.Status == status);
        }

        if (publishedDate is not null)
        {
            var start = new DateTimeOffset(publishedDate.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var end = start.AddDays(1);
            query = query.Where(post =>
                post.PublishedAt != null &&
                post.PublishedAt >= start &&
                post.PublishedAt < end);
        }

        if (TryGetArchiveRange(archive, out var archiveStart, out var archiveEnd))
        {
            query = query.Where(post =>
                post.PublishedAt != null &&
                post.PublishedAt >= archiveStart &&
                post.PublishedAt < archiveEnd);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = NormalizeLanguageCode(languageCode) switch
            {
                "tr" => query.Where(post =>
                    EF.Functions.ILike(post.TitleTr ?? string.Empty, pattern) ||
                    EF.Functions.ILike(post.SubtitleTr ?? string.Empty, pattern) ||
                    EF.Functions.ILike(post.ContentTr ?? string.Empty, pattern)),
                "pt" => query.Where(post =>
                    EF.Functions.ILike(post.TitlePt ?? string.Empty, pattern) ||
                    EF.Functions.ILike(post.SubtitlePt ?? string.Empty, pattern) ||
                    EF.Functions.ILike(post.ContentPt ?? string.Empty, pattern)),
                "en" => query.Where(post =>
                    EF.Functions.ILike(post.TitleEn ?? string.Empty, pattern) ||
                    EF.Functions.ILike(post.SubtitleEn ?? string.Empty, pattern) ||
                    EF.Functions.ILike(post.ContentEn ?? string.Empty, pattern)),
                _ => query.Where(post =>
                    EF.Functions.ILike(post.TitleEn ?? string.Empty, pattern) ||
                    EF.Functions.ILike(post.TitleTr ?? string.Empty, pattern) ||
                    EF.Functions.ILike(post.TitlePt ?? string.Empty, pattern) ||
                    EF.Functions.ILike(post.SubtitleEn ?? string.Empty, pattern) ||
                    EF.Functions.ILike(post.SubtitleTr ?? string.Empty, pattern) ||
                    EF.Functions.ILike(post.SubtitlePt ?? string.Empty, pattern) ||
                    EF.Functions.ILike(post.ContentEn ?? string.Empty, pattern) ||
                    EF.Functions.ILike(post.ContentTr ?? string.Empty, pattern) ||
                    EF.Functions.ILike(post.ContentPt ?? string.Empty, pattern))
            };
        }

        IQueryable<PostEntity> ordered = query
            .AsNoTracking()
            .OrderByDescending(post => post.PublishedAt ?? post.CreatedAt);

        if (take is > 0)
        {
            ordered = ordered.Take(Math.Min(take.Value, 200));
        }

        return ordered.ToPostDtos(includeContent, includeTaxonomies);
    }

    public async Task<List<PostDto>> EnrichSeoMetadataAsync(
        IEnumerable<PostDto> source,
        string? languageCode = null,
        CancellationToken cancellationToken = default)
    {
        var posts = source.ToList();
        if (posts.Count == 0)
        {
            return posts;
        }

        var enriched = await AttachSeoMetadataAsync(posts, posts[0].WebsiteId, cancellationToken);
        var normalizedLanguage = NormalizeLanguageCode(languageCode);
        return normalizedLanguage is null
            ? enriched
            : enriched
                .Select(post => post with
                {
                    SeoMetadata = post.SeoMetadata
                        .Where(metadata => metadata.LanguageCode == normalizedLanguage)
                        .ToList()
                })
                .ToList();
    }

    public async Task<int> CountAsync(
        bool publishedOnly = true,
        string postType = "post",
        long? websiteId = null,
        CancellationToken cancellationToken = default)
        => await BuildPostQuery(await websites.ResolveIdAsync(websiteId, cancellationToken), publishedOnly, postType).CountAsync(cancellationToken);

    public async Task<List<PostDto>> RecentAsync(
        int take = 5,
        long? websiteId = null,
        CancellationToken cancellationToken = default)
    {
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        var posts = await BuildPostQuery(resolvedWebsiteId, publishedOnly: true, postType: "post")
            .OrderByDescending(post => post.PublishedAt ?? post.CreatedAt)
            .Take(Math.Clamp(take, 1, 20))
            .ToPostDtos(includeContent: false)
            .ToListAsync(cancellationToken);
        return await AttachSeoMetadataAsync(posts, resolvedWebsiteId, cancellationToken);
    }

    public async Task<AdjacentPostsDto?> AdjacentAsync(
        string slug,
        long? websiteId = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedSlug = NormalizeSlug(slug);
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        var current = await BuildPostQuery(resolvedWebsiteId, publishedOnly: true, postType: "post")
            .Where(post => post.Slug == normalizedSlug)
            .Select(post => new { post.Id })
            .SingleOrDefaultAsync(cancellationToken);

        if (current is null)
        {
            return null;
        }

        var previous = await BuildPostQuery(resolvedWebsiteId, publishedOnly: true, postType: "post")
            .Where(post => post.Id < current.Id)
            .OrderByDescending(post => post.Id)
            .Take(1)
            .ToPostDtos(includeContent: false)
            .SingleOrDefaultAsync(cancellationToken);
        var next = await BuildPostQuery(resolvedWebsiteId, publishedOnly: true, postType: "post")
            .Where(post => post.Id > current.Id)
            .OrderBy(post => post.Id)
            .Take(1)
            .ToPostDtos(includeContent: false)
            .SingleOrDefaultAsync(cancellationToken);

        return new AdjacentPostsDto
        {
            Previous = previous,
            Next = next
        };
    }

    public async Task<List<PostArchiveDto>> ArchivesAsync(
        int take = 12,
        long? websiteId = null,
        CancellationToken cancellationToken = default)
    {
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        var publishedDates = await BuildPostQuery(resolvedWebsiteId, publishedOnly: true, postType: "post")
            .Where(post => post.PublishedAt != null)
            .Select(post => post.PublishedAt!.Value)
            .ToListAsync(cancellationToken);

        return publishedDates
            .GroupBy(date => new { date.Year, date.Month })
            .OrderByDescending(group => group.Key.Year)
            .ThenByDescending(group => group.Key.Month)
            .Take(Math.Clamp(take, 1, 60))
            .Select(group => new PostArchiveDto
            {
                Key = $"{group.Key.Year}-{group.Key.Month:D2}",
                Year = group.Key.Year,
                Month = group.Key.Month,
                Count = group.Count()
            })
            .ToList();
    }

    public async Task<PostDto?> FindBySlugAsync(
        string slug,
        string postType = "post",
        long? websiteId = null,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        var post = await db.Posts
            .AsNoTracking()
            .Where(post =>
                post.WebsiteId == resolvedWebsiteId &&
                post.PostType == postType &&
                post.Slug == NormalizeSlug(slug) &&
                (post.Status == PostStatus.Published ||
                 (post.Status == PostStatus.Scheduled && post.PublishedAt <= now)))
            .ToPostDtos()
            .SingleOrDefaultAsync(cancellationToken);

        return await AttachSeoMetadataAsync(post, cancellationToken);
    }

    public async Task<PostDto?> FindByIdAsync(
        long id,
        long? websiteId = null,
        bool requirePublished = false,
        CancellationToken cancellationToken = default)
    {
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        var query = db.Posts
            .AsNoTracking()
            .Where(post => post.Id == id && post.WebsiteId == resolvedWebsiteId);

        if (requirePublished)
        {
            var now = DateTimeOffset.UtcNow;
            query = query.Where(post =>
                post.Status == PostStatus.Published ||
                (post.Status == PostStatus.Scheduled && post.PublishedAt <= now));
        }

        var post = await query
            .ToPostDtos()
            .SingleOrDefaultAsync(cancellationToken);

        return await AttachSeoMetadataAsync(post, cancellationToken);
    }

    public async Task<PostDto> CreateAsync(
        UpsertPostRequest request,
        CancellationToken cancellationToken = default)
    {
        var websiteId = await websites.ResolveIdAsync(request.WebsiteId, cancellationToken);
        var post = new PostEntity
        {
            WebsiteId = websiteId,
            CreatedAt = DateTimeOffset.UtcNow,
            PostType = string.IsNullOrWhiteSpace(request.PostType) ? "post" : request.PostType.Trim(),
            TitleTr = ToTitleCase(request.TitleTr, "tr"),
            TitleEn = ToTitleCase(request.TitleEn, "en"),
            TitlePt = ToTitleCase(request.TitlePt, "pt"),
            SubtitleTr = ToTitleCase(request.SubtitleTr, "tr"),
            SubtitleEn = ToTitleCase(request.SubtitleEn, "en"),
            SubtitlePt = ToTitleCase(request.SubtitlePt, "pt"),
            Slug = NormalizeSlug(request.Slug),
            ContentTr = request.ContentTr,
            ContentEn = request.ContentEn,
            ContentPt = request.ContentPt,
            Status = request.Status,
            PublishedAt = ResolvePublishedAt(request),
            FeaturedImageId = request.FeaturedImageId
        };

        db.Posts.Add(post);
        await SyncTaxonomyAsync(post, request.CategoryIds, request.TagIds, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var created = await db.Posts.AsNoTracking()
            .Where(x => x.Id == post.Id)
            .ToPostDtos()
            .SingleAsync(cancellationToken);
        return (await AttachSeoMetadataAsync(created, cancellationToken))!;
    }

    public async Task<PostDto?> UpdateAsync(
        long id,
        UpsertPostRequest request,
        CancellationToken cancellationToken = default)
    {
        var post = await db.Posts
            .Include(x => x.Categories)
            .Include(x => x.Tags)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (post is null)
        {
            return null;
        }

        if (request.WebsiteId is not null)
        {
            post.WebsiteId = await websites.ResolveIdAsync(request.WebsiteId, cancellationToken);
        }

        post.TitleTr = ToTitleCase(request.TitleTr, "tr");
        post.TitleEn = ToTitleCase(request.TitleEn, "en");
        post.TitlePt = ToTitleCase(request.TitlePt, "pt");
        post.SubtitleTr = ToTitleCase(request.SubtitleTr, "tr");
        post.SubtitleEn = ToTitleCase(request.SubtitleEn, "en");
        post.SubtitlePt = ToTitleCase(request.SubtitlePt, "pt");
        post.PostType = string.IsNullOrWhiteSpace(request.PostType) ? "post" : request.PostType.Trim();
        post.Slug = NormalizeSlug(request.Slug);
        post.ContentTr = request.ContentTr;
        post.ContentEn = request.ContentEn;
        post.ContentPt = request.ContentPt;
        post.Status = request.Status;
        post.PublishedAt = ResolvePublishedAt(request);
        post.FeaturedImageId = request.FeaturedImageId;
        post.UpdatedAt = DateTimeOffset.UtcNow;

        await SyncTaxonomyAsync(post, request.CategoryIds, request.TagIds, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var updated = await db.Posts.AsNoTracking()
            .Where(x => x.Id == post.Id)
            .ToPostDtos()
            .SingleAsync(cancellationToken);
        return await AttachSeoMetadataAsync(updated, cancellationToken);
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        await db.SeoMetadata
            .Where(metadata => metadata.EntityType == "post" && metadata.EntityId == id)
            .ExecuteDeleteAsync(cancellationToken);
        return await db.Posts.Where(post => post.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
    }

    private async Task<PostDto?> AttachSeoMetadataAsync(PostDto? post, CancellationToken cancellationToken)
    {
        if (post is null)
        {
            return null;
        }

        var metadata = await seoMetadata.ListForEntitiesAsync(
            post.WebsiteId,
            "post",
            [post.Id],
            cancellationToken);
        return post with { SeoMetadata = metadata };
    }

    private async Task<List<PostDto>> AttachSeoMetadataAsync(
        List<PostDto> posts,
        long websiteId,
        CancellationToken cancellationToken)
    {
        if (posts.Count == 0)
        {
            return posts;
        }

        var metadata = await seoMetadata.ListForEntitiesAsync(
            websiteId,
            "post",
            posts.Select(post => post.Id).ToArray(),
            cancellationToken);
        var metadataByPost = metadata.ToLookup(item => item.EntityId);
        return posts
            .Select(post => post with { SeoMetadata = metadataByPost[post.Id].ToList() })
            .ToList();
    }

    private IQueryable<PostEntity> BuildPostQuery(long websiteId, bool publishedOnly, string? postType)
    {
        var query = db.Posts.AsNoTracking().Where(post => post.WebsiteId == websiteId);

        if (publishedOnly)
        {
            var now = DateTimeOffset.UtcNow;
            query = query.Where(post =>
                post.Status == PostStatus.Published ||
                (post.Status == PostStatus.Scheduled && post.PublishedAt <= now));
        }

        if (!string.IsNullOrWhiteSpace(postType))
        {
            query = query.Where(post => post.PostType == postType);
        }

        return query;
    }

    private static bool TryGetArchiveRange(string? archive, out DateTimeOffset start, out DateTimeOffset end)
    {
        start = default;
        end = default;
        if (string.IsNullOrWhiteSpace(archive) ||
            !DateOnly.TryParseExact($"{archive}-01", "yyyy-MM-dd", out var month))
        {
            return false;
        }

        start = new DateTimeOffset(month.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        end = start.AddMonths(1);
        return true;
    }

    private static string? NormalizeLanguageCode(string? languageCode)
        => languageCode?.Trim().ToLowerInvariant() switch
        {
            "tr" or "tr-tr" => "tr",
            "pt" or "pt-br" => "pt",
            "en" or "en-us" or "en-gb" => "en",
            _ => null
        };

    private static DateTimeOffset? ResolvePublishedAt(UpsertPostRequest request)
        => request.Status switch
        {
            PostStatus.Published => request.PublishedAt ?? DateTimeOffset.UtcNow,
            PostStatus.Scheduled when request.PublishedAt is null =>
                throw new ArgumentException("PublishedAt is required for scheduled posts."),
            _ => request.PublishedAt
        };

    private static string? ToTitleCase(string? value, string locale)
    {
        var normalized = StripHtml(value);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return null;
        }

        HashSet<string> smallWords = locale switch
        {
            "en" => ["a", "an", "and", "as", "at", "but", "by", "for", "from", "in", "into", "nor", "of", "on", "or", "the", "to", "with"],
            "pt" => ["a", "as", "e", "em", "o", "os", "um", "uma", "de", "da", "das", "do", "dos", "na", "nas", "no", "nos", "por", "que"],
            _ => []
        };
        var tokens = Regex.Split(normalized, "(\\s+)", RegexOptions.None, TimeSpan.FromMilliseconds(100));
        var wordCount = tokens.Count(token => !string.IsNullOrWhiteSpace(token));
        var wordIndex = 0;
        var forceCap = true;
        var result = new List<string>();

        foreach (var token in tokens)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                result.Add(token);
                continue;
            }

            var segments = token.Split('-');
            for (var segmentIndex = 0; segmentIndex < segments.Length; segmentIndex++)
            {
                var segment = segments[segmentIndex];
                var bare = Regex.Replace(segment, @"^[^\wÀ-ÿÇçĞğİıÖöŞşÜü]+|[^\wÀ-ÿÇçĞğİıÖöŞşÜü]+$", string.Empty, RegexOptions.None, TimeSpan.FromMilliseconds(100));
                if (string.IsNullOrWhiteSpace(bare))
                {
                    continue;
                }

                var lowerBare = locale == "tr"
                    ? bare.Replace('I', 'ı').Replace('İ', 'i').ToLowerInvariant()
                    : bare.ToLowerInvariant();
                var shouldSmall = locale is "en" or "pt"
                    && smallWords.Contains(lowerBare)
                    && !forceCap
                    && wordIndex < wordCount - 1
                    && segmentIndex == 0;
                var converted = shouldSmall ? lowerBare : CapitalizeWord(lowerBare, locale);
                segments[segmentIndex] = segment.Replace(bare, converted, StringComparison.Ordinal);
            }

            var convertedToken = string.Join('-', segments);
            result.Add(convertedToken);
            forceCap = convertedToken.EndsWith(':');
            wordIndex++;
        }

        var output = string.Join(string.Empty, result).Trim();
        return output.Length <= 1_000 ? output : output[..1_000].Trim();
    }

    private static string StripHtml(string? html)
        => Regex.Replace(
            Regex.Replace(html ?? string.Empty, "<.*?>", " ", RegexOptions.None, TimeSpan.FromMilliseconds(100)),
            "\\s+",
            " ",
            RegexOptions.None,
            TimeSpan.FromMilliseconds(100)).Trim();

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

    private static string NormalizeSlug(string slug)
    {
        var normalized = slug.Trim().Trim('/').ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("Slug is required.");
        }

        return normalized;
    }

    private async Task SyncTaxonomyAsync(
        PostEntity post,
        IReadOnlyList<long> categoryIds,
        IReadOnlyList<long> tagIds,
        CancellationToken cancellationToken)
    {
        var categories = categoryIds.Distinct().ToList();
        var tags = tagIds.Distinct().ToList();

        List<long> existingCategoryIds = categories.Count == 0
            ? []
            : await db.Categories
            .Where(category => categories.Contains(category.Id))
            .Select(category => category.Id)
            .ToListAsync(cancellationToken);

        post.Categories.RemoveAll(link => !existingCategoryIds.Contains(link.CategoryId));
        foreach (var categoryId in existingCategoryIds)
        {
            if (post.Categories.All(link => link.CategoryId != categoryId))
            {
                post.Categories.Add(new PostCategoryEntity { CategoryId = categoryId });
            }
        }

        List<long> existingTagIds = tags.Count == 0
            ? []
            : await db.Tags
            .Where(tag => tags.Contains(tag.Id))
            .Select(tag => tag.Id)
            .ToListAsync(cancellationToken);

        post.Tags.RemoveAll(link => !existingTagIds.Contains(link.TagId));
        foreach (var tagId in existingTagIds)
        {
            if (post.Tags.All(link => link.TagId != tagId))
            {
                post.Tags.Add(new PostTagEntity { TagId = tagId });
            }
        }
    }
}
