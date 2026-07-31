using System.ComponentModel.DataAnnotations;

namespace AutoPress.Storage.Entities;

public sealed class CategoryEntity
{
    [Key]
    public long Id { get; set; }

    public long WebsiteId { get; set; }
    public WebsiteEntity Website { get; set; } = null!;

    public long? WordPressId { get; set; }
    public string? TitleTr { get; set; }
    public string? TitleEn { get; set; }
    public string? TitlePt { get; set; }
    public required string Slug { get; set; }
    public string? ContentTr { get; set; }
    public string? ContentEn { get; set; }
    public string? ContentPt { get; set; }
    public long? FeaturedImageId { get; set; }
    public MediaFileEntity? FeaturedImage { get; set; }
    public long? ParentId { get; set; }
    public CategoryEntity? Parent { get; set; }
    public List<PostCategoryEntity> Posts { get; set; } = [];
}
