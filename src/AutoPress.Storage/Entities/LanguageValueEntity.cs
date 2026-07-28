namespace AutoPress.Storage.Entities;

public sealed class LanguageValueEntity
{
    public long LanguageId { get; set; }
    public LanguageEntity Language { get; set; } = null!;
    public required string Key { get; set; }
    public LanguageKeyEntity? LanguageKey { get; set; }
    public required string Value { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
