using System.ComponentModel.DataAnnotations;
using AutoPress.Models.Users;

namespace AutoPress.Storage.Entities;

public sealed class UserEntity
{
    [Key]
    public int Id { get; set; }

    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public required string Email { get; set; }
    public required string Password { get; set; }
    public DateTimeOffset? PasswordSetAt { get; set; }
    public UserType Type { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
