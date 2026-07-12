using System.ComponentModel.DataAnnotations;

namespace AutoPress.Storage.Entities;

public sealed class ContentPromptEntity
{
    [Key]
    public long Id { get; set; }

    public DateOnly PromptDate { get; set; }
    public int PromptOrder { get; set; }
    public long? CategoryId { get; set; }
    public CategoryEntity? Category { get; set; }
    public string? TopicTitle { get; set; }
    public required string PromptText { get; set; }
    public string? ArticleText { get; set; }
    public required string PromptFilePath { get; set; }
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
