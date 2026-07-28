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
