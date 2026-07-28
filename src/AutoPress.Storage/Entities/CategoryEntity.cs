using System.ComponentModel.DataAnnotations;

namespace AutoPress.Storage.Entities;

public sealed class CategoryEntity
{
    [Key]
    public long Id { get; set; }

    public long WebsiteId { get; set; }
    public WebsiteEntity Website { get; set; } = null!;

    public long? WordPressId { get; set; }
    public required string Name { get; set; }
    public required string Slug { get; set; }
    public string? Description { get; set; }
    public long? ParentId { get; set; }
    public CategoryEntity? Parent { get; set; }
    public List<PostCategoryEntity> Posts { get; set; } = [];
}
