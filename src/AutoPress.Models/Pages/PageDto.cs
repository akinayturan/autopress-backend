namespace AutoPress.Models.Pages;

using AutoPress.Models.Media;
using AutoPress.Models.Posts;
using AutoPress.Models.Seo;

public sealed record PageDto
{
    public long Id { get; init; }
    public long WebsiteId { get; init; }
    public long? WordPressId { get; init; }
    public string? TitleTr { get; init; }
    public string? TitleEn { get; init; }
    public string? TitlePt { get; init; }
    public required string Slug { get; init; }
    public string? ContentTr { get; init; }
    public string? ContentEn { get; init; }
    public string? ContentPt { get; init; }
    public string? Excerpt { get; init; }
    public PostStatus Status { get; init; }
    public DateTimeOffset? PublishedAt { get; init; }
    public IReadOnlyList<SeoMetadataDto> SeoMetadata { get; init; } = [];
    public long? FeaturedImageId { get; init; }
    public MediaFileDto? FeaturedImage { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
}
