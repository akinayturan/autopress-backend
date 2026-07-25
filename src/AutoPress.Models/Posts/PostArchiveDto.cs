namespace AutoPress.Models.Posts;

public sealed record PostArchiveDto
{
    public required string Key { get; init; }
    public int Year { get; init; }
    public int Month { get; init; }
    public int Count { get; init; }
}
