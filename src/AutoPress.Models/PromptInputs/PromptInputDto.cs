namespace AutoPress.Models.PromptInputs;

public sealed record PromptInputDto
{
    public long Id { get; init; }
    public long WebsiteId { get; init; }
    public DateOnly PromptDate { get; init; }
    public TimeOnly? PromptTime { get; init; }
    public int PromptOrder { get; init; }
    public long? PromptId { get; init; }
    public string? PromptName { get; init; }
    public string? PromptKey { get; init; }
    public long? CategoryId { get; init; }
    public string? CategoryName { get; init; }
    public string? CategorySlug { get; init; }
    public string? TopicTitle { get; init; }
    public required string TemplateFilePath { get; init; }
    public string? ArticleFilePath { get; init; }
    public string? ImageFilePath { get; init; }
    public long? MediaFileId { get; init; }
    public string? MediaFileName { get; init; }
    public string? MediaPublicUrl { get; init; }
    public required string Status { get; init; }
    public DateTimeOffset? ScheduledAt { get; init; }
    public long? PostId { get; init; }
    public string? PostSlug { get; init; }
    public string? PostUrl { get; init; }
    public DateTimeOffset? PublishedAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
}
