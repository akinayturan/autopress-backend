using AutoPress.Models.Posts;
using AutoPress.Storage.Entities;

namespace AutoPress.Query.Projections;

public static class PostProjections
{
    public static IQueryable<PostDto> ToPostDtos(
        this IQueryable<PostEntity> query,
        bool includeContent = true,
        bool includeTaxonomies = true,
        bool includeLegacyFields = true)
        => query.Select(post => new PostDto
        {
            Id = post.Id,
            WebsiteId = post.WebsiteId,
            WordPressId = post.WordPressId,
            PostType = post.PostType,
            Title = includeLegacyFields ? post.Title : string.Empty,
            TitleTr = post.TitleTr,
            TitleEn = post.TitleEn,
            TitlePt = post.TitlePt,
            SubtitleTr = post.SubtitleTr,
            SubtitleEn = post.SubtitleEn,
            SubtitlePt = post.SubtitlePt,
            Slug = post.Slug,
            Content = includeContent && includeLegacyFields ? post.Content : string.Empty,
            ContentTr = includeContent ? post.ContentTr : null,
            ContentEn = includeContent ? post.ContentEn : null,
            ContentPt = includeContent ? post.ContentPt : null,
            Status = post.Status,
            PublishedAt = post.PublishedAt,
            FeaturedImageId = post.FeaturedImageId,
            FeaturedImage = post.FeaturedImage == null ? null : new()
            {
                Id = post.FeaturedImage.Id,
                WebsiteId = post.FeaturedImage.WebsiteId,
                WordPressId = post.FeaturedImage.WordPressId,
                FileName = post.FeaturedImage.FileName,
                StoragePath = post.FeaturedImage.StoragePath,
                PublicUrl = post.FeaturedImage.PublicUrl,
                ContentType = post.FeaturedImage.ContentType,
                Size = post.FeaturedImage.Size,
                AltText = post.FeaturedImage.AltText,
                CreatedAt = post.FeaturedImage.CreatedAt
            },
            Categories = includeTaxonomies ? post.Categories
                .OrderBy(category => category.Category.TitleEn ?? category.Category.TitleTr ?? category.Category.TitlePt)
                .Select(category => new AutoPress.Models.Taxonomy.CategoryDto
                {
                    Id = category.Category.Id,
                    WebsiteId = category.Category.WebsiteId,
                    WordPressId = category.Category.WordPressId,
                    TitleTr = category.Category.TitleTr,
                    TitleEn = category.Category.TitleEn,
                    TitlePt = category.Category.TitlePt,
                    Slug = category.Category.Slug,
                    ContentTr = category.Category.ContentTr,
                    ContentEn = category.Category.ContentEn,
                    ContentPt = category.Category.ContentPt,
                    ParentId = category.Category.ParentId
                })
                .ToList() : new List<AutoPress.Models.Taxonomy.CategoryDto>(),
            Tags = includeTaxonomies ? post.Tags
                .OrderBy(tag => tag.Tag.Name)
                .Select(tag => new AutoPress.Models.Taxonomy.TagDto
                {
                    Id = tag.Tag.Id,
                    WebsiteId = tag.Tag.WebsiteId,
                    WordPressId = tag.Tag.WordPressId,
                    Name = tag.Tag.Name,
                    Slug = tag.Tag.Slug,
                    Description = tag.Tag.Description
                })
                .ToList() : new List<AutoPress.Models.Taxonomy.TagDto>(),
            CreatedAt = post.CreatedAt,
            UpdatedAt = post.UpdatedAt
        });
}
