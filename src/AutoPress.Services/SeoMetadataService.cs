using AutoPress.Models.Seo;
using AutoPress.Query.Projections;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Services;

public sealed class SeoMetadataService(AppDbContext db, WebsiteService websites)
{
    private static readonly HashSet<string> EntityTypes = ["post", "page", "category"];

    public async Task<List<SeoMetadataDto>> ListAsync(
        long? websiteId = null,
        string? entityType = null,
        long? entityId = null,
        long? languageId = null,
        string? languageCode = null,
        CancellationToken cancellationToken = default)
    {
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        var query = db.SeoMetadata.AsNoTracking().Where(metadata => metadata.WebsiteId == resolvedWebsiteId);

        if (!string.IsNullOrWhiteSpace(entityType))
        {
            query = query.Where(metadata => metadata.EntityType == NormalizeEntityType(entityType));
        }

        if (entityId is not null)
        {
            query = query.Where(metadata => metadata.EntityId == entityId);
        }

        if (languageId is not null)
        {
            query = query.Where(metadata => metadata.LanguageId == languageId);
        }

        if (!string.IsNullOrWhiteSpace(languageCode))
        {
            var normalizedLanguageCode = NormalizeLanguageCode(languageCode);
            query = query.Where(metadata => metadata.Language.LanguageCode == normalizedLanguageCode);
        }

        var metadata = await query
            .OrderBy(metadata => metadata.EntityType)
            .ThenBy(metadata => metadata.EntityId)
            .ThenBy(metadata => metadata.Language.Priority)
            .ToSeoMetadataDtos()
            .ToListAsync(cancellationToken);

        return await AddEntityTitlesAsync(metadata, cancellationToken);
    }

    public async Task<SeoMetadataDto?> FindAsync(long id, CancellationToken cancellationToken = default)
    {
        var metadata = await db.SeoMetadata.AsNoTracking()
            .Where(metadata => metadata.Id == id)
            .ToSeoMetadataDtos()
            .SingleOrDefaultAsync(cancellationToken);

        return metadata is null
            ? null
            : (await AddEntityTitlesAsync([metadata], cancellationToken)).Single();
    }

    public Task<List<SeoMetadataDto>> ListForEntitiesAsync(
        long websiteId,
        string entityType,
        IReadOnlyCollection<long> entityIds,
        CancellationToken cancellationToken = default)
    {
        var normalizedEntityType = NormalizeEntityType(entityType);
        return db.SeoMetadata
            .AsNoTracking()
            .Where(metadata =>
                metadata.WebsiteId == websiteId &&
                metadata.EntityType == normalizedEntityType &&
                entityIds.Contains(metadata.EntityId))
            .OrderBy(metadata => metadata.Language.Priority)
            .ToSeoMetadataDtos()
            .ToListAsync(cancellationToken);
    }

    public async Task<SeoMetadataDto> CreateAsync(UpsertSeoMetadataRequest request, CancellationToken cancellationToken = default)
    {
        var websiteId = await websites.ResolveIdAsync(request.WebsiteId, cancellationToken);
        var metadata = new SeoMetadataEntity
        {
            WebsiteId = websiteId,
            EntityType = NormalizeEntityType(request.EntityType),
            EntityId = request.EntityId,
            LanguageId = request.LanguageId,
            Title = NormalizeOptional(request.Title),
            Description = NormalizeOptional(request.Description),
            CanonicalPath = NormalizeCanonicalPath(request.CanonicalPath),
            Robots = NormalizeRobots(request.Robots),
            ImageMediaFileId = request.ImageMediaFileId,
            CreatedAt = DateTimeOffset.UtcNow
        };

        await ValidateReferencesAsync(metadata, cancellationToken);
        db.SeoMetadata.Add(metadata);
        await db.SaveChangesAsync(cancellationToken);

        return await FindAsync(metadata.Id, cancellationToken)
            ?? throw new InvalidOperationException("SEO metadata could not be loaded after create.");
    }

    public async Task<SeoMetadataDto?> UpdateAsync(long id, UpsertSeoMetadataRequest request, CancellationToken cancellationToken = default)
    {
        var metadata = await db.SeoMetadata.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (metadata is null)
        {
            return null;
        }

        metadata.WebsiteId = await websites.ResolveIdAsync(request.WebsiteId ?? metadata.WebsiteId, cancellationToken);
        metadata.EntityType = NormalizeEntityType(request.EntityType);
        metadata.EntityId = request.EntityId;
        metadata.LanguageId = request.LanguageId;
        metadata.Title = NormalizeOptional(request.Title);
        metadata.Description = NormalizeOptional(request.Description);
        metadata.CanonicalPath = NormalizeCanonicalPath(request.CanonicalPath);
        metadata.Robots = NormalizeRobots(request.Robots);
        metadata.ImageMediaFileId = request.ImageMediaFileId;
        metadata.UpdatedAt = DateTimeOffset.UtcNow;

        await ValidateReferencesAsync(metadata, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await FindAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default)
        => await db.SeoMetadata.Where(metadata => metadata.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    private async Task ValidateReferencesAsync(SeoMetadataEntity metadata, CancellationToken cancellationToken)
    {
        var entityExists = metadata.EntityType switch
        {
            "post" => await db.Posts.AnyAsync(post => post.Id == metadata.EntityId && post.WebsiteId == metadata.WebsiteId, cancellationToken),
            "page" => await db.Pages.AnyAsync(page => page.Id == metadata.EntityId && page.WebsiteId == metadata.WebsiteId, cancellationToken),
            "category" => await db.Categories.AnyAsync(category => category.Id == metadata.EntityId && category.WebsiteId == metadata.WebsiteId, cancellationToken),
            _ => false
        };

        if (!entityExists)
        {
            throw new ArgumentException("SEO target was not found for the selected website.");
        }

        if (metadata.ImageMediaFileId is not null)
        {
            var imageExists = await db.MediaFiles.AnyAsync(media =>
                media.Id == metadata.ImageMediaFileId && media.WebsiteId == metadata.WebsiteId,
                cancellationToken);
            if (!imageExists)
            {
                throw new ArgumentException("SEO image must belong to the selected website.");
            }
        }

        var languageExists = await db.Languages.AnyAsync(language =>
            language.Id == metadata.LanguageId && language.Enabled,
            cancellationToken);
        if (!languageExists)
        {
            throw new ArgumentException("An enabled language is required for SEO metadata.");
        }
    }

    private static string NormalizeEntityType(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        return EntityTypes.Contains(normalized)
            ? normalized
            : throw new ArgumentException("EntityType must be post, page, or category.");
    }

    private static string NormalizeLanguageCode(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        return string.IsNullOrWhiteSpace(normalized)
            ? throw new ArgumentException("LanguageCode is required.")
            : normalized;
    }

    private static string? NormalizeCanonicalPath(string? value)
    {
        var normalized = NormalizeOptional(value);
        if (normalized is null)
        {
            return null;
        }

        return normalized.StartsWith('/') || Uri.TryCreate(normalized, UriKind.Absolute, out _)
            ? normalized
            : "/" + normalized;
    }

    private static string? NormalizeRobots(string? value)
    {
        var normalized = NormalizeOptional(value)?.ToLowerInvariant();
        return normalized is null or "index,follow" or "noindex,follow" or "noindex,nofollow"
            ? normalized
            : throw new ArgumentException("Robots must use a supported robots directive.");
    }

    private static string? NormalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }

    private async Task<List<SeoMetadataDto>> AddEntityTitlesAsync(
        List<SeoMetadataDto> metadata,
        CancellationToken cancellationToken)
    {
        var postIds = metadata.Where(item => item.EntityType == "post").Select(item => item.EntityId).Distinct().ToArray();
        var pageIds = metadata.Where(item => item.EntityType == "page").Select(item => item.EntityId).Distinct().ToArray();
        var categoryIds = metadata.Where(item => item.EntityType == "category").Select(item => item.EntityId).Distinct().ToArray();

        var postTitles = await db.Posts
            .Where(post => postIds.Contains(post.Id))
            .ToDictionaryAsync(
                post => post.Id,
                post => post.TitleEn ?? post.TitleTr ?? post.TitlePt ?? post.Title,
                cancellationToken);
        var pageTitles = await db.Pages
            .Where(page => pageIds.Contains(page.Id))
            .ToDictionaryAsync(
                page => page.Id,
                page => page.TitleEn ?? page.TitleTr ?? page.TitlePt ?? page.Slug,
                cancellationToken);
        var categoryTitles = await db.Categories
            .Where(category => categoryIds.Contains(category.Id))
            .ToDictionaryAsync(
                category => category.Id,
                category => category.TitleEn ?? category.TitleTr ?? category.TitlePt ?? category.Slug,
                cancellationToken);

        return metadata.Select(item => item with
        {
            EntityTitle = item.EntityType switch
            {
                "post" => postTitles.GetValueOrDefault(item.EntityId),
                "page" => pageTitles.GetValueOrDefault(item.EntityId),
                "category" => categoryTitles.GetValueOrDefault(item.EntityId),
                _ => null
            }
        }).ToList();
    }
}
