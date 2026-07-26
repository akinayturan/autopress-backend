namespace AutoPress.Models.Taxonomy;

public sealed record UpsertTagRequest
{
    public required string Name { get; init; }
    public string? Slug { get; init; }
    public string? Description { get; init; }
}
