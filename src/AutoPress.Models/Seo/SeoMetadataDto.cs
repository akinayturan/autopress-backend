namespace AutoPress.Models.Seo;

using AutoPress.Models.Languages;
using AutoPress.Models.Media;

public sealed record SeoMetadataDto
{
    public long Id { get; init; }
    public long WebsiteId { get; init; }
    public string? WebsiteName { get; init; }
    public required string EntityType { get; init; }
    public long EntityId { get; init; }
    public string? EntityTitle { get; init; }
    public long LanguageId { get; init; }
    public required LanguageDto Language { get; init; }
    public required string LanguageCode { get; init; }
    public string? Title { get; init; }
    public string? Description { get; init; }
    public string? CanonicalPath { get; init; }
    public string? Robots { get; init; }
    public long? ImageMediaFileId { get; init; }
    public MediaFileDto? ImageMediaFile { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
}
