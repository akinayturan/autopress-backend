using System.ComponentModel.DataAnnotations;

namespace AutoPress.Storage.Entities;

public sealed class PromptPostEntity
{
    [Key]
    public long Id { get; set; }

    public long WebsiteId { get; set; }
    public WebsiteEntity Website { get; set; } = null!;

    public long PromptInputId { get; set; }
    public PromptInputEntity PromptInput { get; set; } = null!;
    public long? PostId { get; set; }
    public PostEntity? Post { get; set; }
    public long? WordPressPostId { get; set; }
    public string? Slug { get; set; }
    public string? PostUrl { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public string? PublishResult { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
