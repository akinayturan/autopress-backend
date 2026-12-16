using System.ComponentModel.DataAnnotations;
using AutoPress.Models.Comments;

namespace AutoPress.Storage.Entities;

/// <summary>
/// A comment imported from a WordPress WXR export, attached to a post of one
/// website. Commenter email and IP addresses from the export are deliberately
/// never stored, so they cannot leak through the API or the generated site.
/// The public identity of a comment is (WebsiteId, WordPressId).
/// </summary>
public sealed class CommentEntity
{
    [Key]
    public long Id { get; set; }

    public long WebsiteId { get; set; }
    public WebsiteEntity Website { get; set; } = null!;

    public long PostId { get; set; }
    public PostEntity Post { get; set; } = null!;

    /// <summary>wp:comment_id from the export; the idempotent import key together with WebsiteId.</summary>
    public long? WordPressId { get; set; }

    /// <summary>Reply link rebuilt after the parent comment row exists (null for top-level).</summary>
    public long? ParentCommentId { get; set; }
    public CommentEntity? ParentComment { get; set; }
    public List<CommentEntity> Replies { get; set; } = [];

    /// <summary>Public display name only (empty source names become a placeholder).</summary>
    public required string AuthorName { get; set; }

    /// <summary>Source comment body; HTML is stripped when served publicly.</summary>
    public required string Content { get; set; }

    public CommentStatus Status { get; set; }

    /// <summary>Raw wp:comment_approved value retained for auditing ("1", "0", "spam", "post-trashed", ...).</summary>
    public string? WordPressStatus { get; set; }

    /// <summary>Raw wp:comment_type ("comment", "pingback", "trackback"); only "comment" is publicly listed.</summary>
    public required string CommentType { get; set; }

    /// <summary>Original comment timestamp (wp:comment_date_gmt).</summary>
    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }
}
