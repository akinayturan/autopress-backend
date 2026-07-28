namespace AutoPress.Models.Media;

using System.Text.Json.Serialization;

public sealed record MediaFileDto
{
    public long Id { get; init; }
    public long WebsiteId { get; init; }
    public long? WordPressId { get; init; }
    public required string FileName { get; init; }
    public required string StoragePath { get; init; }
    public required string PublicUrl { get; init; }
    public required string ContentType { get; init; }
    public long Size { get; init; }
    public string? AltText { get; init; }
    public DateTimeOffset CreatedAt { get; init; }

    [JsonPropertyName("name")]
    public string Name => FileName;

    [JsonPropertyName("access_url")]
    public string AccessUrl => PublicUrl;
}
