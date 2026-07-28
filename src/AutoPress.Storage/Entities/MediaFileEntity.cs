using System.ComponentModel.DataAnnotations;

namespace AutoPress.Storage.Entities;

public sealed class MediaFileEntity
{
    [Key]
    public long Id { get; set; }

    public long WebsiteId { get; set; }
    public WebsiteEntity Website { get; set; } = null!;

    public long? WordPressId { get; set; }
    public required string FileName { get; set; }
    public required string StoragePath { get; set; }
    public required string PublicUrl { get; set; }
    public required string ContentType { get; set; }
    public long Size { get; set; }
    public string? AltText { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
