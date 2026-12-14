using System.ComponentModel.DataAnnotations;

namespace AutoPress.Storage.Entities;

public sealed class PromptCronRunEntity
{
    public Guid Id { get; set; }
    public long WebsiteId { get; set; }
    public long PromptInputId { get; set; }
    public PromptInputEntity PromptInput { get; set; } = null!;
    public DateOnly PromptDate { get; set; }
    public string Status { get; set; } = "Queued";
    public string Stage { get; set; } = "English";
    public int Attempts { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset AvailableAt { get; set; }
    public DateTimeOffset? LeaseUntil { get; set; }
    [ConcurrencyCheck]
    public Guid? LeaseId { get; set; }
    public string? Error { get; set; }
    public string? EnglishJson { get; set; }
    public string? MetadataJson { get; set; }
    public string? TurkishJson { get; set; }
    public string? PortugueseJson { get; set; }
    public byte[]? Cover { get; set; }
    public string? CoverType { get; set; }
    public long? PostId { get; set; }
    public string? PostUrl { get; set; }
}
