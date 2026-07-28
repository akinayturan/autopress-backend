using AutoPress.Models.Pages;
using AutoPress.Storage.Entities;

namespace AutoPress.Query.Projections;

public static class PageProjections
{
    public static IQueryable<PageDto> ToPageDtos(this IQueryable<PageEntity> query, bool includeContent = true)
        => query.Select(page => new PageDto
        {
            Id = page.Id,
            WebsiteId = page.WebsiteId,
            WordPressId = page.WordPressId,
            Title = page.Title,
            TitleTr = page.TitleTr,
            TitleEn = page.TitleEn,
            TitlePt = page.TitlePt,
            Slug = page.Slug,
            Content = includeContent ? page.Content : string.Empty,
            ContentTr = includeContent ? page.ContentTr : null,
            ContentEn = includeContent ? page.ContentEn : null,
            ContentPt = includeContent ? page.ContentPt : null,
            Excerpt = page.Excerpt,
            Status = page.Status,
            PublishedAt = page.PublishedAt,
            SeoTitle = page.SeoTitle,
            SeoDescription = page.SeoDescription,
            CanonicalUrl = page.CanonicalUrl,
            NoIndex = page.NoIndex,
            FeaturedImageId = page.FeaturedImageId,
            FeaturedImage = page.FeaturedImage == null ? null : new()
            {
                Id = page.FeaturedImage.Id,
                WebsiteId = page.FeaturedImage.WebsiteId,
                WordPressId = page.FeaturedImage.WordPressId,
                FileName = page.FeaturedImage.FileName,
                StoragePath = page.FeaturedImage.StoragePath,
                PublicUrl = page.FeaturedImage.PublicUrl,
                ContentType = page.FeaturedImage.ContentType,
                Size = page.FeaturedImage.Size,
                AltText = page.FeaturedImage.AltText,
                CreatedAt = page.FeaturedImage.CreatedAt
            },
            CreatedAt = page.CreatedAt,
            UpdatedAt = page.UpdatedAt
        });
}
