namespace AutoPress.Models.Sites;

/// <summary>
/// A category in the site-scoped public read contract, with the number of
/// publicly visible posts it contains.
/// </summary>
public sealed record PublicCategoryDto
{
    public long Id { get; init; }
    public required string Slug { get; init; }
    public string? TitleTr { get; init; }
    public string? TitleEn { get; init; }
    public string? TitlePt { get; init; }
    public string? Description { get; init; }
    public string? ParentSlug { get; init; }
    public int PublishedPostCount { get; init; }
}

/// <summary>
/// A tag in the site-scoped public read contract, with the number of
/// publicly visible posts it contains.
/// </summary>
public sealed record PublicTagDto
{
    public long Id { get; init; }
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public int PublishedPostCount { get; init; }
}

/// <summary>
/// An approved comment on a publicly visible post. Only approved records of
/// type "comment" appear here; commenter email and IP addresses are never
/// stored, so they can never be exposed. Content is stripped of HTML tags
/// before it is served.
/// </summary>
public sealed record PublicCommentDto
{
    public long Id { get; init; }
    public long PostId { get; init; }
    public required string PostSlug { get; init; }
    /// <summary>The publicly listed parent comment id, or null for top-level comments.</summary>
    public long? ParentCommentId { get; init; }
    public required string AuthorName { get; init; }
    public required string Content { get; init; }
    /// <summary>Original comment timestamp from the source.</summary>
    public DateTimeOffset PublishedAt { get; init; }
}
