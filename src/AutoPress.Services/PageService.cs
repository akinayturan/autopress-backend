using AutoPress.Models.Pages;
using AutoPress.Models.Posts;
using AutoPress.Query.Projections;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Services;

public sealed class PageService(AppDbContext db, WebsiteService websites, SeoMetadataService seoMetadata)
{
    public async Task<List<PageDto>> ListAsync(
        bool publishedOnly = false,
        bool includeContent = false,
        long? websiteId = null,
        bool includeNoindex = false,
        CancellationToken cancellationToken = default)
    {
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        var query = db.Pages.AsNoTracking().Where(page => page.WebsiteId == resolvedWebsiteId);

        if (publishedOnly)
        {
            query = query.Where(page => page.Status == PostStatus.Published);
            if (!includeNoindex)
            {
                query = query.Where(page =>
                    !db.SeoMetadata.Any(metadata =>
                        metadata.WebsiteId == page.WebsiteId &&
                        metadata.EntityType == "page" &&
                        metadata.EntityId == page.Id &&
                        metadata.Robots != null &&
                        metadata.Robots.StartsWith("noindex")));
            }
        }

        return await query
            .OrderBy(page => page.TitleEn ?? page.TitleTr ?? page.TitlePt)
            .ToPageDtos(includeContent)
            .ToListAsync(cancellationToken);
    }

    public async Task<PageDto?> FindBySlugAsync(
        string slug,
        long? websiteId = null,
        bool requirePublished = false,
        CancellationToken cancellationToken = default)
    {
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        var query = db.Pages
            .AsNoTracking()
            .Where(page => page.WebsiteId == resolvedWebsiteId && page.Slug == NormalizeSlug(slug));

        if (requirePublished)
        {
            query = query.Where(page => page.Status == PostStatus.Published);
        }

        var page = await query
            .ToPageDtos()
            .SingleOrDefaultAsync(cancellationToken);

        return await AttachSeoMetadataAsync(page, cancellationToken);
    }

    public async Task<PageDto?> FindByIdAsync(
        long id,
        long? websiteId = null,
        bool requirePublished = false,
        CancellationToken cancellationToken = default)
    {
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        var query = db.Pages
            .AsNoTracking()
            .Where(item => item.Id == id && item.WebsiteId == resolvedWebsiteId);

        if (requirePublished)
        {
            query = query.Where(page => page.Status == PostStatus.Published);
        }

        var page = await query
            .ToPageDtos()
            .SingleOrDefaultAsync(cancellationToken);
        return await AttachSeoMetadataAsync(page, cancellationToken);
    }

    public async Task<PageDto> CreateAsync(
        UpsertPageRequest request,
        CancellationToken cancellationToken = default)
    {
        var websiteId = await websites.ResolveIdAsync(request.WebsiteId, cancellationToken);
        var page = new PageEntity
        {
            WebsiteId = websiteId,
            CreatedAt = DateTimeOffset.UtcNow,
            TitleTr = NormalizeOptional(request.TitleTr),
            TitleEn = NormalizeOptional(request.TitleEn),
            TitlePt = NormalizeOptional(request.TitlePt),
            Slug = NormalizeSlug(request.Slug),
            ContentTr = request.ContentTr,
            ContentEn = request.ContentEn,
            ContentPt = request.ContentPt,
            Status = request.Status,
            PublishedAt = ResolvePublishedAt(request),
            FeaturedImageId = request.FeaturedImageId
        };

        EnsureLocalizedTitle(page);
        db.Pages.Add(page);
        await db.SaveChangesAsync(cancellationToken);

        var created = await db.Pages.AsNoTracking()
            .Where(x => x.Id == page.Id)
            .ToPageDtos()
            .SingleAsync(cancellationToken);
        return (await AttachSeoMetadataAsync(created, cancellationToken))!;
    }

    public async Task<PageDto?> UpdateAsync(
        long id,
        UpsertPageRequest request,
        CancellationToken cancellationToken = default)
    {
        var page = await db.Pages.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (page is null)
        {
            return null;
        }

        if (request.WebsiteId is not null)
        {
            page.WebsiteId = await websites.ResolveIdAsync(request.WebsiteId, cancellationToken);
        }

        page.TitleTr = NormalizeOptional(request.TitleTr);
        page.TitleEn = NormalizeOptional(request.TitleEn);
        page.TitlePt = NormalizeOptional(request.TitlePt);
        page.Slug = NormalizeSlug(request.Slug);
        page.ContentTr = request.ContentTr;
        page.ContentEn = request.ContentEn;
        page.ContentPt = request.ContentPt;
        page.Status = request.Status;
        page.PublishedAt = ResolvePublishedAt(request);
        page.FeaturedImageId = request.FeaturedImageId;
        page.UpdatedAt = DateTimeOffset.UtcNow;

        EnsureLocalizedTitle(page);
        await db.SaveChangesAsync(cancellationToken);

        var updated = await db.Pages.AsNoTracking()
            .Where(x => x.Id == page.Id)
            .ToPageDtos()
            .SingleAsync(cancellationToken);
        return await AttachSeoMetadataAsync(updated, cancellationToken);
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        await db.SeoMetadata
            .Where(metadata => metadata.EntityType == "page" && metadata.EntityId == id)
            .ExecuteDeleteAsync(cancellationToken);
        return await db.Pages
            .Where(page => page.Id == id)
            .ExecuteDeleteAsync(cancellationToken) > 0;
    }

    private async Task<PageDto?> AttachSeoMetadataAsync(PageDto? page, CancellationToken cancellationToken)
    {
        if (page is null)
        {
            return null;
        }

        var metadata = await seoMetadata.ListForEntitiesAsync(
            page.WebsiteId,
            "page",
            [page.Id],
            cancellationToken);
        return page with { SeoMetadata = metadata };
    }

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

    private static void EnsureLocalizedTitle(PageEntity page)
    {
        if (string.IsNullOrWhiteSpace(page.TitleEn) &&
            string.IsNullOrWhiteSpace(page.TitleTr) &&
            string.IsNullOrWhiteSpace(page.TitlePt))
        {
            throw new ArgumentException("At least one localized title is required.");
        }
    }

    private static string? NormalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }
}
