using System.Text.Json.Serialization;

namespace AutoPress.Models.Languages;

public sealed record LanguageDto
{
    public long Id { get; init; }
    public required string Name { get; init; }

    [JsonPropertyName("language_name")]
    public required string LanguageName { get; init; }

    [JsonPropertyName("language_code")]
    public required string LanguageCode { get; init; }

    public int Priority { get; init; }
    public bool Enabled { get; init; } = true;
    public FileReferenceDto? Icon { get; init; }
    public LanguageDto? Parent { get; init; }

    [JsonPropertyName("precompiled_json")]
    public FileReferenceDto? PrecompiledJson { get; init; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    [JsonPropertyName("updated_at")]
    public DateTimeOffset? UpdatedAt { get; init; }

    public Dictionary<string, string?> Values { get; init; } = [];
}

public sealed record FileReferenceDto
{
    public long Id { get; init; }

    [JsonPropertyName("access_url")]
    public required string AccessUrl { get; init; }
}

public sealed record LanguageKeyDto
{
    public required string Key { get; init; }
    public string? Description { get; init; }
}
