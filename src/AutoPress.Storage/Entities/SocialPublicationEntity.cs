using System.ComponentModel.DataAnnotations;

namespace AutoPress.Storage.Entities;

public sealed class SocialPublicationEntity
{
    [Key]
    public long Id { get; set; }

    public long WebsiteId { get; set; }
    public WebsiteEntity Website { get; set; } = null!;

    public long PromptInputId { get; set; }
    public PromptInputEntity PromptInput { get; set; } = null!;
    public required string Platform { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? AltText { get; set; }
    public string? Hashtags { get; set; }
    public string? BoardId { get; set; }
    public string? BoardSectionId { get; set; }
    public string? ExternalId { get; set; }
    public string? ExternalUrl { get; set; }
    public string? SocialLink { get; set; }
    public string? PublishResult { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
