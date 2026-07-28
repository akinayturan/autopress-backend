using System.ComponentModel.DataAnnotations;

namespace AutoPress.Storage.Entities;

public sealed class PromptInputEntity
{
    [Key]
    public long Id { get; set; }

    public long WebsiteId { get; set; }
    public WebsiteEntity Website { get; set; } = null!;

    public DateOnly PromptDate { get; set; }
    public TimeOnly? PromptTime { get; set; }
    public int PromptOrder { get; set; }
    public long? PromptId { get; set; }
    public PromptEntity? Prompt { get; set; }
    public long? CategoryId { get; set; }
    public CategoryEntity? Category { get; set; }
    public string? TopicTitle { get; set; }
    public required string TemplateFilePath { get; set; }
    public string? ArticleFilePath { get; set; }
    public string? ImageFilePath { get; set; }
    public long? MediaFileId { get; set; }
    public MediaFileEntity? MediaFile { get; set; }
    public required string Status { get; set; }
    public DateTimeOffset? ScheduledAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public PromptPostEntity? PromptPost { get; set; }
    public List<SocialPublicationEntity> SocialPublications { get; set; } = [];
}
