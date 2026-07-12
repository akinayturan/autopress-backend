namespace AutoPress.Models.Posts;

using AutoPress.Models.Media;
using AutoPress.Models.Taxonomy;

public sealed record PostDto
{
    public long Id { get; init; }
    public long? WordPressId { get; init; }
    public string PostType { get; init; } = "post";
    public required string Title { get; init; }
    public string? TitleTr { get; init; }
    public string? TitleEn { get; init; }
    public string? TitlePt { get; init; }
    public string? SubtitleTr { get; init; }
    public string? SubtitleEn { get; init; }
    public string? SubtitlePt { get; init; }
    public required string Slug { get; init; }
    public required string Content { get; init; }
    public string? ContentTr { get; init; }
    public string? ContentEn { get; init; }
    public string? ContentPt { get; init; }
    public string? Excerpt { get; init; }
    public PostStatus Status { get; init; }
    public DateTimeOffset? PublishedAt { get; init; }
    public string? SeoTitle { get; init; }
    public string? SeoDescription { get; init; }
    public string? CanonicalUrl { get; init; }
    public bool NoIndex { get; init; }
    public long? FeaturedImageId { get; init; }
    public MediaFileDto? FeaturedImage { get; init; }
    public IReadOnlyList<CategoryDto> Categories { get; init; } = [];
    public IReadOnlyList<TagDto> Tags { get; init; } = [];
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
}
