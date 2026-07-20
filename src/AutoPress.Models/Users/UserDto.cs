using System.Text.Json.Serialization;

namespace AutoPress.Models.Users;

public sealed record UserDto
{
    public int? Id { get; init; }

    [JsonPropertyName("first_name")]
    public string? FirstName { get; init; }

    [JsonPropertyName("last_name")]
    public string? LastName { get; init; }

    public required string Email { get; init; }

    [JsonPropertyName("is_password_present")]
    public bool? IsPasswordPresent { get; init; }

    public string? Password { get; init; }

    [JsonPropertyName("password_updated_at")]
    public DateTimeOffset? PasswordUpdatedAt { get; init; }

    public UserType? Type { get; init; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }
}
