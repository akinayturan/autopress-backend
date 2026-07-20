using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoPress.Storage.Entities;

public sealed class TokenEntity
{
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    [Key]
    public Guid Id { get; set; }

    public required string Password { get; set; }
    public bool ShouldDispose { get; set; }
    public int UserId { get; set; }
    public required string ClientId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public UserEntity User { get; set; } = null!;
}
