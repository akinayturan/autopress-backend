namespace AutoPress.Models.PromptInputs;

public sealed record LinkPromptInputPostRequest
{
    public long? PostId { get; init; }
    public string? Slug { get; init; }
    public string? PostUrl { get; init; }
    public DateTimeOffset? PublishedAt { get; init; }
    public string? PublishResult { get; init; }
}
