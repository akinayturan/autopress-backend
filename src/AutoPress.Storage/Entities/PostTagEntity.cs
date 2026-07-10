namespace AutoPress.Storage.Entities;

public sealed class PostTagEntity
{
    public long PostId { get; set; }
    public PostEntity Post { get; set; } = null!;
    public long TagId { get; set; }
    public TagEntity Tag { get; set; } = null!;
}
