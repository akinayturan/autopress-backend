namespace AutoPress.Models.Prompts;

public sealed record UpsertPromptRequest
{
    public long? WebsiteId { get; init; }
    public required string Name { get; init; }
    public required string Key { get; init; }
    public string? Description { get; init; }
    public required string Content { get; init; }
    public bool IsActive { get; init; }
}
