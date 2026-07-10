namespace AutoPress.Storage.Entities;

public sealed class PostCategoryEntity
{
    public long PostId { get; set; }
    public PostEntity Post { get; set; } = null!;
    public long CategoryId { get; set; }
    public CategoryEntity Category { get; set; } = null!;
}
