using System.ComponentModel.DataAnnotations;

namespace AutoPress.Storage.Entities;

public sealed class LanguageEntity
{
    [Key]
    public long Id { get; set; }

    public bool Enabled { get; set; } = true;
    public int Priority { get; set; }
    public required string Name { get; set; }
    public required string LanguageName { get; set; }
    public required string LanguageCode { get; set; }
    public long? IconId { get; set; }
    public MediaFileEntity? Icon { get; set; }
    public long? ParentId { get; set; }
    public LanguageEntity? Parent { get; set; }
    public List<LanguageValueEntity> Values { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
