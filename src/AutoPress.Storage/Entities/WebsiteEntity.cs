using System.ComponentModel.DataAnnotations;

namespace AutoPress.Storage.Entities;

public sealed class WebsiteEntity
{
    [Key]
    public long Id { get; set; }

    public required string Name { get; set; }
    public required string Slug { get; set; }
    public required string Domain { get; set; }
    public required string DefaultLanguageCode { get; set; }
    public string? GoogleAnalyticsId { get; set; }
    public string? GoogleSiteVerification { get; set; }
    public string? YandexVerification { get; set; }
    public long? LogoMediaFileId { get; set; }
    public MediaFileEntity? LogoMediaFile { get; set; }
    public long? DefaultSocialImageMediaFileId { get; set; }
    public MediaFileEntity? DefaultSocialImageMediaFile { get; set; }
    public bool IsActive { get; set; }
    public bool IsDefault { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
