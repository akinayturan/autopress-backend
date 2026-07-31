using AutoPress.Models.Taxonomy;
using AutoPress.Query.Projections;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace AutoPress.Services;

public sealed class TaxonomyService(AppDbContext db, WebsiteService websites, SeoMetadataService seoMetadata)
{
    public async Task<List<CategoryDto>> ListCategoriesAsync(long? websiteId = null, CancellationToken cancellationToken = default)
    {
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        var categories = await db.Categories
            .AsNoTracking()
            .Where(category => category.WebsiteId == resolvedWebsiteId)
            .OrderBy(category => category.TitleEn ?? category.TitleTr ?? category.TitlePt)
            .ToCategoryDtos()
            .ToListAsync(cancellationToken);

        var metadata = await seoMetadata.ListForEntitiesAsync(
            resolvedWebsiteId,
            "category",
            categories.Select(category => category.Id).ToArray(),
            cancellationToken);
        var metadataByCategory = metadata.ToLookup(item => item.EntityId);
        return categories
            .Select(category => category with { SeoMetadata = metadataByCategory[category.Id].ToList() })
            .ToList();
    }

    public async Task<List<TagDto>> ListTagsAsync(long? websiteId = null, CancellationToken cancellationToken = default)
    {
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        return await db.Tags
            .AsNoTracking()
            .Where(tag => tag.WebsiteId == resolvedWebsiteId)
            .OrderBy(tag => tag.Name)
            .ToTagDtos()
            .ToListAsync(cancellationToken);
    }

    public async Task<CategoryDto?> FindCategoryAsync(long id, CancellationToken cancellationToken = default)
    {
        var category = await db.Categories
            .AsNoTracking()
            .Where(category => category.Id == id)
            .ToCategoryDtos()
            .SingleOrDefaultAsync(cancellationToken);

        if (category is null)
        {
            return null;
        }

        var metadata = await seoMetadata.ListForEntitiesAsync(
            category.WebsiteId,
            "category",
            [category.Id],
            cancellationToken);
        return category with { SeoMetadata = metadata };
    }

    public Task<TagDto?> FindTagAsync(long id, CancellationToken cancellationToken = default)
        => db.Tags
            .AsNoTracking()
            .Where(tag => tag.Id == id)
            .ToTagDtos()
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<CategoryDto> CreateCategoryAsync(
        UpsertCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = new CategoryEntity
        {
            WebsiteId = await websites.ResolveIdAsync(request.WebsiteId, cancellationToken),
            TitleTr = NormalizeOptional(request.TitleTr),
            TitleEn = NormalizeOptional(request.TitleEn),
            TitlePt = NormalizeOptional(request.TitlePt),
            Slug = NormalizeSlug(request.Slug, CategoryTitle(request)),
            ContentTr = NormalizeOptional(request.ContentTr),
            ContentEn = NormalizeOptional(request.ContentEn),
            ContentPt = NormalizeOptional(request.ContentPt),
            FeaturedImageId = request.FeaturedImageId,
            ParentId = request.ParentId
        };

        EnsureCategoryTitle(category);
        await EnsureCategoryParentExistsAsync(category.ParentId, null, category.WebsiteId, cancellationToken);
        await EnsureCategoryImageBelongsToWebsiteAsync(category.FeaturedImageId, category.WebsiteId, cancellationToken);

        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);

        return await FindCategoryAsync(category.Id, cancellationToken)
            ?? throw new InvalidOperationException("Category could not be loaded after create.");
    }

    public async Task<CategoryDto?> UpdateCategoryAsync(
        long id,
        UpsertCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = await db.Categories.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (category is null)
        {
            return null;
        }

        category.TitleTr = NormalizeOptional(request.TitleTr);
        category.TitleEn = NormalizeOptional(request.TitleEn);
        category.TitlePt = NormalizeOptional(request.TitlePt);
        category.Slug = NormalizeSlug(request.Slug, CategoryTitle(request));
        category.ContentTr = NormalizeOptional(request.ContentTr);
        category.ContentEn = NormalizeOptional(request.ContentEn);
        category.ContentPt = NormalizeOptional(request.ContentPt);
        category.FeaturedImageId = request.FeaturedImageId;
        category.ParentId = request.ParentId;

        EnsureCategoryTitle(category);
        await EnsureCategoryParentExistsAsync(category.ParentId, id, category.WebsiteId, cancellationToken);
        await EnsureCategoryImageBelongsToWebsiteAsync(category.FeaturedImageId, category.WebsiteId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return await FindCategoryAsync(category.Id, cancellationToken);
    }

    public async Task<bool> DeleteCategoryAsync(long id, CancellationToken cancellationToken = default)
    {
        await db.Categories
            .Where(category => category.ParentId == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(category => category.ParentId, (long?)null), cancellationToken);

        await db.SeoMetadata
            .Where(metadata => metadata.EntityType == "category" && metadata.EntityId == id)
            .ExecuteDeleteAsync(cancellationToken);

        return await db.Categories
            .Where(category => category.Id == id)
            .ExecuteDeleteAsync(cancellationToken) > 0;
    }

    public async Task<TagDto> CreateTagAsync(
        UpsertTagRequest request,
        CancellationToken cancellationToken = default)
    {
        var tag = new TagEntity
        {
            WebsiteId = await websites.ResolveIdAsync(request.WebsiteId, cancellationToken),
            Name = NormalizeRequired(request.Name, "Name"),
            Slug = NormalizeSlug(request.Slug, request.Name),
            Description = NormalizeOptional(request.Description)
        };

        db.Tags.Add(tag);
        await db.SaveChangesAsync(cancellationToken);

        return await FindTagAsync(tag.Id, cancellationToken)
            ?? throw new InvalidOperationException("Tag could not be loaded after create.");
    }

    public async Task<TagDto?> UpdateTagAsync(
        long id,
        UpsertTagRequest request,
        CancellationToken cancellationToken = default)
    {
        var tag = await db.Tags.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (tag is null)
        {
            return null;
        }

        tag.Name = NormalizeRequired(request.Name, "Name");
        tag.Slug = NormalizeSlug(request.Slug, request.Name);
        tag.Description = NormalizeOptional(request.Description);

        await db.SaveChangesAsync(cancellationToken);

        return await FindTagAsync(tag.Id, cancellationToken);
    }

    public async Task<bool> DeleteTagAsync(long id, CancellationToken cancellationToken = default)
        => await db.Tags
            .Where(tag => tag.Id == id)
            .ExecuteDeleteAsync(cancellationToken) > 0;

    private async Task EnsureCategoryParentExistsAsync(
        long? parentId,
        long? categoryId,
        long websiteId,
        CancellationToken cancellationToken)
    {
        if (parentId is null)
        {
            return;
        }

        if (categoryId == parentId)
        {
            throw new ArgumentException("A category cannot be its own parent.");
        }

        var exists = await db.Categories.AnyAsync(category => category.Id == parentId && category.WebsiteId == websiteId, cancellationToken);
        if (!exists)
        {
            throw new ArgumentException("Parent category was not found.");
        }
    }

    private async Task EnsureCategoryImageBelongsToWebsiteAsync(
        long? mediaFileId,
        long websiteId,
        CancellationToken cancellationToken)
    {
        if (mediaFileId is null)
        {
            return;
        }

        var exists = await db.MediaFiles.AnyAsync(
            media => media.Id == mediaFileId && media.WebsiteId == websiteId,
            cancellationToken);
        if (!exists)
        {
            throw new ArgumentException("Category image must belong to the category website.");
        }
    }

    private static string NormalizeRequired(string value, string field)
    {
        var normalized = value.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException($"{field} is required.");
        }

        return normalized;
    }

    private static string NormalizeSlug(string? slug, string fallback)
    {
        var source = string.IsNullOrWhiteSpace(slug) ? fallback : slug;
        var normalized = NormalizeRequired(source, "Slug")
            .ToLowerInvariant()
            .Replace('ı', 'i')
            .Replace('ğ', 'g')
            .Replace('ü', 'u')
            .Replace('ş', 's')
            .Replace('ö', 'o')
            .Replace('ç', 'c');

        normalized = Regex.Replace(normalized, @"[^a-z0-9]+", "-").Trim('-');
        return string.IsNullOrWhiteSpace(normalized) ? "taxonomy" : normalized;
    }

    private static string? NormalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }

    private static string CategoryTitle(UpsertCategoryRequest request)
        => request.TitleEn ?? request.TitleTr ?? request.TitlePt ?? string.Empty;

    private static void EnsureCategoryTitle(CategoryEntity category)
    {
        if (string.IsNullOrWhiteSpace(category.TitleEn) &&
            string.IsNullOrWhiteSpace(category.TitleTr) &&
            string.IsNullOrWhiteSpace(category.TitlePt))
        {
            throw new ArgumentException("At least one localized category title is required.");
        }
    }
}
