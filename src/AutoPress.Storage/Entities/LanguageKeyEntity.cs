using System.ComponentModel.DataAnnotations;

namespace AutoPress.Storage.Entities;

public sealed class LanguageKeyEntity
{
    [Key]
    public required string Key { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
