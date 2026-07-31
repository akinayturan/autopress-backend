namespace AutoPress.Models.Websites;

public sealed record UpsertWebsiteRequest
{
    public required string Name { get; init; }
    public required string Slug { get; init; }
    public required string Domain { get; init; }
    public string DefaultLanguageCode { get; init; } = "en";
    public string? GoogleAnalyticsId { get; init; }
    public string? GoogleSiteVerification { get; init; }
    public string? YandexVerification { get; init; }
    public long? LogoMediaFileId { get; init; }
    public long? DefaultSocialImageMediaFileId { get; init; }
    public bool IsActive { get; init; } = true;
    public bool IsDefault { get; init; }
}
