namespace AutoPress.Models.Seo;

public sealed record UpsertSeoMetadataRequest
{
    public long? WebsiteId { get; init; }
    public required string EntityType { get; init; }
    public long EntityId { get; init; }
    public required string LanguageCode { get; init; }
    public string? Title { get; init; }
    public string? Description { get; init; }
    public string? CanonicalPath { get; init; }
    public string? Robots { get; init; }
    public long? ImageMediaFileId { get; init; }
}
