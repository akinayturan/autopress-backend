using AutoPress.Models.Taxonomy;
using AutoPress.Storage.Entities;

namespace AutoPress.Query.Projections;

public static class TaxonomyProjections
{
    public static IQueryable<CategoryDto> ToCategoryDtos(this IQueryable<CategoryEntity> query)
        => query.Select(category => new CategoryDto
        {
            Id = category.Id,
            WebsiteId = category.WebsiteId,
            WordPressId = category.WordPressId,
            TitleTr = category.TitleTr,
            TitleEn = category.TitleEn,
            TitlePt = category.TitlePt,
            Slug = category.Slug,
            ContentTr = category.ContentTr,
            ContentEn = category.ContentEn,
            ContentPt = category.ContentPt,
            FeaturedImageId = category.FeaturedImageId,
            FeaturedImage = category.FeaturedImage == null ? null : new()
            {
                Id = category.FeaturedImage.Id,
                WebsiteId = category.FeaturedImage.WebsiteId,
                WordPressId = category.FeaturedImage.WordPressId,
                FileName = category.FeaturedImage.FileName,
                StoragePath = category.FeaturedImage.StoragePath,
                PublicUrl = category.FeaturedImage.PublicUrl,
                ContentType = category.FeaturedImage.ContentType,
                Size = category.FeaturedImage.Size,
                AltText = category.FeaturedImage.AltText,
                CreatedAt = category.FeaturedImage.CreatedAt
            },
            ParentId = category.ParentId
        });

    public static IQueryable<TagDto> ToTagDtos(this IQueryable<TagEntity> query)
        => query.Select(tag => new TagDto
        {
            Id = tag.Id,
            WebsiteId = tag.WebsiteId,
            WordPressId = tag.WordPressId,
            Name = tag.Name,
            Slug = tag.Slug,
            Description = tag.Description
        });
}
