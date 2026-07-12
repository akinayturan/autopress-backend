using System.ComponentModel.DataAnnotations;
using AutoPress.Models.Posts;

namespace AutoPress.Storage.Entities;

public sealed class PostEntity
{
    [Key]
    public long Id { get; set; }

    public long? WordPressId { get; set; }
    public required string PostType { get; set; }
    public required string Title { get; set; }
    public string? TitleTr { get; set; }
    public string? TitleEn { get; set; }
    public string? TitlePt { get; set; }
    public string? SubtitleTr { get; set; }
    public string? SubtitleEn { get; set; }
    public string? SubtitlePt { get; set; }
    public required string Slug { get; set; }
    public required string Content { get; set; }
    public string? ContentTr { get; set; }
    public string? ContentEn { get; set; }
    public string? ContentPt { get; set; }
    public string? Excerpt { get; set; }
    public PostStatus Status { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public string? SeoTitle { get; set; }
    public string? SeoDescription { get; set; }
    public string? CanonicalUrl { get; set; }
    public bool NoIndex { get; set; }
    public long? FeaturedImageId { get; set; }
    public MediaFileEntity? FeaturedImage { get; set; }
    public List<PostCategoryEntity> Categories { get; set; } = [];
    public List<PostTagEntity> Tags { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
