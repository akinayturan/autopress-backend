using System.ComponentModel.DataAnnotations;

namespace AutoPress.Storage.Entities;

public sealed class TagEntity
{
    [Key]
    public long Id { get; set; }

    public long? WordPressId { get; set; }
    public required string Name { get; set; }
    public required string Slug { get; set; }
    public string? Description { get; set; }
    public List<PostTagEntity> Posts { get; set; } = [];
}
