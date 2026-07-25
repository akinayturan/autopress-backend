namespace AutoPress.Models.Posts;

public sealed record AdjacentPostsDto
{
    public PostDto? Previous { get; init; }
    public PostDto? Next { get; init; }
}
