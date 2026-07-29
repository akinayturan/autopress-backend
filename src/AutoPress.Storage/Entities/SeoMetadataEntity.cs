using System.ComponentModel.DataAnnotations;

namespace AutoPress.Storage.Entities;

public sealed class SeoMetadataEntity
{
    [Key]
    public long Id { get; set; }

    public long WebsiteId { get; set; }
    public WebsiteEntity Website { get; set; } = null!;
    public required string EntityType { get; set; }
    public long EntityId { get; set; }
    public long LanguageId { get; set; }
    public LanguageEntity Language { get; set; } = null!;
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? CanonicalPath { get; set; }
    public string? Robots { get; set; }
    public long? ImageMediaFileId { get; set; }
    public MediaFileEntity? ImageMediaFile { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
