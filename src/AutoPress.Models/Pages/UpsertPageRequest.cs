namespace AutoPress.Models.Pages;

using AutoPress.Models.Posts;

public sealed record UpsertPageRequest
{
    public long? WebsiteId { get; init; }
    public required string Title { get; init; }
    public string? TitleTr { get; init; }
    public string? TitleEn { get; init; }
    public string? TitlePt { get; init; }
    public required string Slug { get; init; }
    public string Content { get; init; } = string.Empty;
    public string? ContentTr { get; init; }
    public string? ContentEn { get; init; }
    public string? ContentPt { get; init; }
    public string? Excerpt { get; init; }
    public PostStatus Status { get; init; } = PostStatus.Published;
    public DateTimeOffset? PublishedAt { get; init; }
    public string? SeoTitle { get; init; }
    public string? SeoDescription { get; init; }
    public string? CanonicalUrl { get; init; }
    public bool NoIndex { get; init; }
    public long? FeaturedImageId { get; init; }
}
