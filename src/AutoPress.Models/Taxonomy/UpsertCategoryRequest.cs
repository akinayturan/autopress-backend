namespace AutoPress.Models.Taxonomy;

public sealed record UpsertCategoryRequest
{
    public long? WebsiteId { get; init; }
    public required string Name { get; init; }
    public string? Slug { get; init; }
    public string? Description { get; init; }
    public long? ParentId { get; init; }
}
