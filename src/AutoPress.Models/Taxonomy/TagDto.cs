namespace AutoPress.Models.Taxonomy;

public sealed record TagDto
{
    public long Id { get; init; }
    public long WebsiteId { get; init; }
    public long? WordPressId { get; init; }
    public required string Name { get; init; }
    public required string Slug { get; init; }
    public string? Description { get; init; }
}
