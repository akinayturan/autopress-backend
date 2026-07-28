namespace AutoPress.Models.PromptInputs;

public sealed record UpsertPromptInputRequest
{
    public long? WebsiteId { get; init; }
    public DateOnly PromptDate { get; init; }
    public TimeOnly? PromptTime { get; init; }
    public int PromptOrder { get; init; }
    public long? PromptId { get; init; }
    public long? CategoryId { get; init; }
    public string? TopicTitle { get; init; }
    public required string TemplateFilePath { get; init; }
    public string? ArticleFilePath { get; init; }
    public string? ImageFilePath { get; init; }
    public long? MediaFileId { get; init; }
    public required string Status { get; init; }
    public DateTimeOffset? ScheduledAt { get; init; }
}
