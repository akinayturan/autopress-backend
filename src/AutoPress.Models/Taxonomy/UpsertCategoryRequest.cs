namespace AutoPress.Models.Taxonomy;

public sealed record UpsertCategoryRequest
{
    public long? WebsiteId { get; init; }
    public string? TitleTr { get; init; }
    public string? TitleEn { get; init; }
    public string? TitlePt { get; init; }
    public string? Slug { get; init; }
    public string? ContentTr { get; init; }
    public string? ContentEn { get; init; }
    public string? ContentPt { get; init; }
    public long? FeaturedImageId { get; init; }
    public long? ParentId { get; init; }
}
