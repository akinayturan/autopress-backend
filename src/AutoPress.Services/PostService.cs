using AutoPress.Models.Posts;
using AutoPress.Query.Projections;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Services;

public sealed class PostService(AppDbContext db)
{
    public Task<List<PostDto>> ListAsync(
        string? category = null,
        string? tag = null,
        bool publishedOnly = false,
        CancellationToken cancellationToken = default)
    {
        var query = db.Posts.AsNoTracking();

        if (publishedOnly)
        {
            query = query.Where(post => post.Status == PostStatus.Published && post.NoIndex == false);
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(post => post.Categories.Any(x => x.Category.Slug == NormalizeSlug(category)));
        }

        if (!string.IsNullOrWhiteSpace(tag))
        {
            query = query.Where(post => post.Tags.Any(x => x.Tag.Slug == NormalizeSlug(tag)));
        }

        return query
            .AsNoTracking()
            .OrderByDescending(post => post.PublishedAt ?? post.CreatedAt)
            .ToPostDtos()
            .ToListAsync(cancellationToken);
    }

    public Task<PostDto?> FindBySlugAsync(string slug, CancellationToken cancellationToken = default)
        => db.Posts
            .AsNoTracking()
            .Where(post => post.Slug == NormalizeSlug(slug))
            .ToPostDtos()
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<PostDto> CreateAsync(
        UpsertPostRequest request,
        CancellationToken cancellationToken = default)
    {
        var post = new PostEntity
        {
            CreatedAt = DateTimeOffset.UtcNow,
            Title = request.Title.Trim(),
            Slug = NormalizeSlug(request.Slug),
            Content = request.Content,
            Excerpt = request.Excerpt?.Trim(),
            Status = request.Status,
            PublishedAt = ResolvePublishedAt(request),
            SeoTitle = request.SeoTitle?.Trim(),
            SeoDescription = request.SeoDescription?.Trim(),
            CanonicalUrl = request.CanonicalUrl?.Trim(),
            NoIndex = request.NoIndex,
            FeaturedImageId = request.FeaturedImageId
        };

        db.Posts.Add(post);
        await SyncTaxonomyAsync(post, request.CategoryIds, request.TagIds, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return await db.Posts.AsNoTracking()
            .Where(x => x.Id == post.Id)
            .ToPostDtos()
            .SingleAsync(cancellationToken);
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

        post.Title = request.Title.Trim();
        post.Slug = NormalizeSlug(request.Slug);
        post.Content = request.Content;
        post.Excerpt = request.Excerpt?.Trim();
        post.Status = request.Status;
        post.PublishedAt = ResolvePublishedAt(request);
        post.SeoTitle = request.SeoTitle?.Trim();
        post.SeoDescription = request.SeoDescription?.Trim();
        post.CanonicalUrl = request.CanonicalUrl?.Trim();
        post.NoIndex = request.NoIndex;
        post.FeaturedImageId = request.FeaturedImageId;
        post.UpdatedAt = DateTimeOffset.UtcNow;

        await SyncTaxonomyAsync(post, request.CategoryIds, request.TagIds, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return await db.Posts.AsNoTracking()
            .Where(x => x.Id == post.Id)
            .ToPostDtos()
            .SingleAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default)
        => await db.Posts.Where(post => post.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    private static DateTimeOffset? ResolvePublishedAt(UpsertPostRequest request)
        => request.Status switch
        {
            PostStatus.Published => request.PublishedAt ?? DateTimeOffset.UtcNow,
            PostStatus.Scheduled when request.PublishedAt is null =>
                throw new ArgumentException("PublishedAt is required for scheduled posts."),
            _ => request.PublishedAt
        };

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
