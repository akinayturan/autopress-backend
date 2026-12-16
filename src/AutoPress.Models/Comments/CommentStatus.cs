namespace AutoPress.Models.Comments;

/// <summary>
/// Moderation state of an imported WordPress comment. The default (0) is a
/// non-public state so a value that was never mapped can never leak publicly.
/// </summary>
public enum CommentStatus
{
    /// <summary>Awaiting moderation; never publicly visible.</summary>
    Pending = 0,

    /// <summary>Approved in the source; publicly visible on published posts.</summary>
    Approved = 1,

    /// <summary>Marked as spam in the source; never publicly visible.</summary>
    Spam = 2,

    /// <summary>Trashed in the source (including 'post-trashed'); never publicly visible.</summary>
    Trash = 3
}
