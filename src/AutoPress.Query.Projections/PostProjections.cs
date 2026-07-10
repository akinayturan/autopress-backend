using AutoPress.Models.Posts;
using AutoPress.Storage.Entities;

namespace AutoPress.Query.Projections;

public static class PostProjections
{
    public static IQueryable<PostDto> ToPostDtos(this IQueryable<PostEntity> query)
        => query.Select(post => new PostDto
        {
            Id = post.Id,
            WordPressId = post.WordPressId,
            Title = post.Title,
            Slug = post.Slug,
            Content = post.Content,
            Excerpt = post.Excerpt,
            Status = post.Status,
            PublishedAt = post.PublishedAt,
            SeoTitle = post.SeoTitle,
            SeoDescription = post.SeoDescription,
            CanonicalUrl = post.CanonicalUrl,
            NoIndex = post.NoIndex,
            FeaturedImageId = post.FeaturedImageId,
            FeaturedImage = post.FeaturedImage == null ? null : new()
            {
                Id = post.FeaturedImage.Id,
                WordPressId = post.FeaturedImage.WordPressId,
                FileName = post.FeaturedImage.FileName,
                StoragePath = post.FeaturedImage.StoragePath,
                PublicUrl = post.FeaturedImage.PublicUrl,
                ContentType = post.FeaturedImage.ContentType,
                Size = post.FeaturedImage.Size,
                AltText = post.FeaturedImage.AltText,
                CreatedAt = post.FeaturedImage.CreatedAt
            },
            Categories = post.Categories
                .OrderBy(category => category.Category.Name)
                .Select(category => new AutoPress.Models.Taxonomy.CategoryDto
                {
                    Id = category.Category.Id,
                    WordPressId = category.Category.WordPressId,
                    Name = category.Category.Name,
                    Slug = category.Category.Slug,
                    Description = category.Category.Description,
                    ParentId = category.Category.ParentId
                })
                .ToList(),
            Tags = post.Tags
                .OrderBy(tag => tag.Tag.Name)
                .Select(tag => new AutoPress.Models.Taxonomy.TagDto
                {
                    Id = tag.Tag.Id,
                    WordPressId = tag.Tag.WordPressId,
                    Name = tag.Tag.Name,
                    Slug = tag.Tag.Slug,
                    Description = tag.Tag.Description
                })
                .ToList(),
            CreatedAt = post.CreatedAt,
            UpdatedAt = post.UpdatedAt
        });
}
