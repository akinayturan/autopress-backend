using AutoPress.Models.Pages;
using AutoPress.Models.Posts;
using AutoPress.Query.Projections;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Services;

public sealed class PageService(AppDbContext db)
{
    public Task<List<PageDto>> ListAsync(
        bool publishedOnly = false,
        bool includeContent = false,
        CancellationToken cancellationToken = default)
    {
        var query = db.Posts
            .AsNoTracking()
            .Where(page => page.PostType == "page");

        if (publishedOnly)
        {
            query = query.Where(page => page.Status == PostStatus.Published && page.NoIndex == false);
        }

        return query
            .OrderBy(page => page.Title)
            .ToPageDtos(includeContent)
            .ToListAsync(cancellationToken);
    }

    public Task<PageDto?> FindBySlugAsync(string slug, CancellationToken cancellationToken = default)
        => db.Posts
            .AsNoTracking()
            .Where(page => page.PostType == "page" && page.Slug == NormalizeSlug(slug))
            .ToPageDtos()
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<PageDto> CreateAsync(
        UpsertPageRequest request,
        CancellationToken cancellationToken = default)
    {
        var page = new PostEntity
        {
            CreatedAt = DateTimeOffset.UtcNow,
            PostType = "page",
            Title = request.Title.Trim(),
            TitleTr = request.TitleTr?.Trim(),
            TitleEn = request.TitleEn?.Trim(),
            TitlePt = request.TitlePt?.Trim(),
            Slug = NormalizeSlug(request.Slug),
            Content = request.Content,
            ContentTr = request.ContentTr,
            ContentEn = request.ContentEn,
            ContentPt = request.ContentPt,
            Excerpt = request.Excerpt?.Trim(),
            Status = request.Status,
            PublishedAt = ResolvePublishedAt(request),
            SeoTitle = request.SeoTitle?.Trim(),
            SeoDescription = request.SeoDescription?.Trim(),
            CanonicalUrl = request.CanonicalUrl?.Trim(),
            NoIndex = request.NoIndex,
            FeaturedImageId = request.FeaturedImageId
        };

        db.Posts.Add(page);
        await db.SaveChangesAsync(cancellationToken);

        return await db.Posts.AsNoTracking()
            .Where(x => x.Id == page.Id)
            .ToPageDtos()
            .SingleAsync(cancellationToken);
    }

    public async Task<PageDto?> UpdateAsync(
        long id,
        UpsertPageRequest request,
        CancellationToken cancellationToken = default)
    {
        var page = await db.Posts.SingleOrDefaultAsync(
            x => x.Id == id && x.PostType == "page",
            cancellationToken);

        if (page is null)
        {
            return null;
        }

        page.Title = request.Title.Trim();
        page.TitleTr = request.TitleTr?.Trim();
        page.TitleEn = request.TitleEn?.Trim();
        page.TitlePt = request.TitlePt?.Trim();
        page.Slug = NormalizeSlug(request.Slug);
        page.Content = request.Content;
        page.ContentTr = request.ContentTr;
        page.ContentEn = request.ContentEn;
        page.ContentPt = request.ContentPt;
        page.Excerpt = request.Excerpt?.Trim();
        page.Status = request.Status;
        page.PublishedAt = ResolvePublishedAt(request);
        page.SeoTitle = request.SeoTitle?.Trim();
        page.SeoDescription = request.SeoDescription?.Trim();
        page.CanonicalUrl = request.CanonicalUrl?.Trim();
        page.NoIndex = request.NoIndex;
        page.FeaturedImageId = request.FeaturedImageId;
        page.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        return await db.Posts.AsNoTracking()
            .Where(x => x.Id == page.Id)
            .ToPageDtos()
            .SingleAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default)
        => await db.Posts
            .Where(page => page.Id == id && page.PostType == "page")
            .ExecuteDeleteAsync(cancellationToken) > 0;

    private static DateTimeOffset? ResolvePublishedAt(UpsertPageRequest request)
        => request.Status switch
        {
            PostStatus.Published => request.PublishedAt ?? DateTimeOffset.UtcNow,
            PostStatus.Scheduled when request.PublishedAt is null =>
                throw new ArgumentException("PublishedAt is required for scheduled pages."),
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
}
