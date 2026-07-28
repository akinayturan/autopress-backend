using System.ComponentModel.DataAnnotations;

namespace AutoPress.Storage.Entities;

public sealed class PromptEntity
{
    [Key]
    public long Id { get; set; }

    public long WebsiteId { get; set; }
    public WebsiteEntity Website { get; set; } = null!;

    public required string Name { get; set; }
    public required string Key { get; set; }
    public string? Description { get; set; }
    public required string Content { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public List<PromptInputEntity> PromptInputs { get; set; } = [];
}
