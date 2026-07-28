namespace AutoPress.Models.Prompts;

public sealed record PromptDto
{
    public long Id { get; init; }
    public long WebsiteId { get; init; }
    public required string Name { get; init; }
    public required string Key { get; init; }
    public string? Description { get; init; }
    public required string Content { get; init; }
    public bool IsActive { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
}
