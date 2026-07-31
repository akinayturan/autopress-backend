namespace AutoPress.Models.Websites;

using AutoPress.Models.Media;

public sealed record WebsiteDto
{
    public long Id { get; init; }
    public required string Name { get; init; }
    public required string Slug { get; init; }
    public required string Domain { get; init; }
    public required string DefaultLanguageCode { get; init; }
    public string? GoogleAnalyticsId { get; init; }
    public string? GoogleSiteVerification { get; init; }
    public string? YandexVerification { get; init; }
    public long? LogoMediaFileId { get; init; }
    public MediaFileDto? LogoMediaFile { get; init; }
    public long? DefaultSocialImageMediaFileId { get; init; }
    public MediaFileDto? DefaultSocialImageMediaFile { get; init; }
    public bool IsActive { get; init; }
    public bool IsDefault { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
}
