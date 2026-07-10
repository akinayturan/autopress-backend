namespace AutoPress.Models.Media;

public sealed record MediaFileDto
{
    public long Id { get; init; }
    public long? WordPressId { get; init; }
    public required string FileName { get; init; }
    public required string StoragePath { get; init; }
    public required string PublicUrl { get; init; }
    public required string ContentType { get; init; }
    public long Size { get; init; }
    public string? AltText { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
