namespace AutoPress.Models.Imports;

public sealed record WordPressImportResult
{
    public int ImportedPosts { get; init; }
    public int ImportedCategories { get; init; }
    public int ImportedTags { get; init; }
    public int ImportedMedia { get; init; }
}
