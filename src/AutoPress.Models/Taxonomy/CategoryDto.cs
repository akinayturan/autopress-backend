namespace AutoPress.Models.Taxonomy;

using AutoPress.Models.Seo;
using AutoPress.Models.Media;

public sealed record CategoryDto
{
    public long Id { get; init; }
    public long WebsiteId { get; init; }
    public long? WordPressId { get; init; }
    public string? TitleTr { get; init; }
    public string? TitleEn { get; init; }
    public string? TitlePt { get; init; }
    public required string Slug { get; init; }
    public string? ContentTr { get; init; }
    public string? ContentEn { get; init; }
    public string? ContentPt { get; init; }
    public long? FeaturedImageId { get; init; }
    public MediaFileDto? FeaturedImage { get; init; }
    public long? ParentId { get; init; }
    public IReadOnlyList<SeoMetadataDto> SeoMetadata { get; init; } = [];
}
