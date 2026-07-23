namespace AutoPress.Models.PromptInputs;

public sealed record ResolvedPromptInputDto
{
    public long PromptInputId { get; init; }
    public long PromptId { get; init; }
    public required string PromptName { get; init; }
    public required string PromptKey { get; init; }
    public DateOnly PromptDate { get; init; }
    public TimeOnly? PromptTime { get; init; }
    public int PromptOrder { get; init; }
    public string? CategoryName { get; init; }
    public string? TopicTitle { get; init; }
    public required string Content { get; init; }
}
