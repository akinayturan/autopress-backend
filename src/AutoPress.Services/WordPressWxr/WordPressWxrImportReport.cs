using System.Text.Json.Serialization;

namespace AutoPress.Services.WordPressWxr;

/// <summary>
/// JSON-serializable result of a WXR dry run or real import.
/// Written to a report file next to the import run; never contains credentials.
/// </summary>
public sealed class WordPressWxrImportReport
{
    public DateTimeOffset GeneratedAt { get; init; } = DateTimeOffset.UtcNow;
    public required string XmlPath { get; init; }
    public required string SiteKey { get; init; }
    public long? WebsiteId { get; init; }
    public bool DryRun { get; init; }

    /// <summary>Total WXR items by "post_type:status".</summary>
    public SortedDictionary<string, int> SourceCounts { get; } = new(StringComparer.Ordinal);

    /// <summary>Items skipped because their post type is not mappable.</summary>
    public SortedDictionary<string, int> SkippedTypes { get; } = new(StringComparer.Ordinal);

    /// <summary>WordPress statuses that were mapped to an AutoPress status.</summary>
    public List<WxrStatusMapping> StatusMappings { get; } = [];

    public WxrWriteCounts Planned { get; } = new();

    /// <summary>Actual rows written; zero for dry runs.</summary>
    public WxrWriteCounts Written { get; } = new();

    /// <summary>Slug/path conflicts detected between posts, pages, and reserved routes.</summary>
    public List<WxrUrlConflict> UrlConflicts { get; } = [];

    /// <summary>Explicit permanent redirect mappings (old path changed and is now free).</summary>
    public List<WxrRedirect> Redirects { get; } = [];

    /// <summary>Every imported item that is stored but not publicly visible.</summary>
    public List<WxrNonPublicItem> NonPublicItems { get; } = [];

    public WxrMediaReport Media { get; } = new();

    public WxrSeoReport Seo { get; } = new();

    public WxrCommentsReport Comments { get; } = new();

    public List<string> Warnings { get; } = [];

    /// <summary>Fields and record types present in the export that have no AutoPress mapping.</summary>
    public List<string> Unmapped { get; } = [];
}

public sealed class WxrStatusMapping
{
    public required string SourceStatus { get; init; }
    public required string TargetStatus { get; init; }
    public string? Rule { get; init; }
    public int Count { get; set; }
}

public sealed class WxrWriteCounts
{
    public int PostsCreated { get; set; }
    public int PostsUpdated { get; set; }
    public int PagesCreated { get; set; }
    public int PagesUpdated { get; set; }
    public int CategoriesCreated { get; set; }
    public int CategoriesUpdated { get; set; }
    public int TagsCreated { get; set; }
    public int TagsUpdated { get; set; }
    public int MediaCreated { get; set; }
    public int MediaUpdated { get; set; }
    public int SeoCreated { get; set; }
    public int SeoUpdated { get; set; }
    public int LanguagesCreated { get; set; }
}

public sealed class WxrUrlConflict
{
    public long WordPressId { get; init; }
    public required string PostType { get; init; }
    public string? Title { get; init; }
    /// <summary>The original path from the export (e.g. "/iletisim/").</summary>
    public required string OriginalPath { get; init; }
    /// <summary>The path finally served after conflict resolution.</summary>
    public required string FinalPath { get; init; }
    /// <summary>Who owns the original path now (page/post id or "reserved-route").</summary>
    public required string OwnerOfOriginal { get; init; }
    public required string Action { get; init; }
}

public sealed class WxrRedirect
{
    public long WordPressId { get; init; }
    public required string PostType { get; init; }
    public required string From { get; init; }
    public required string To { get; init; }
    public required string Reason { get; init; }
}

public sealed class WxrNonPublicItem
{
    public long WordPressId { get; init; }
    public required string PostType { get; init; }
    public string? Title { get; init; }
    public required string Slug { get; init; }
    public required string TargetStatus { get; init; }
    /// <summary>The original WordPress status retained for auditing.</summary>
    public required string OriginalStatus { get; init; }
    public DateTimeOffset? PublishedAt { get; init; }
}

public sealed class WxrMediaReport
{
    public int AttachmentRecords { get; set; }
    public int MediaCreated { get; set; }
    public int MediaUpdated { get; set; }
    /// <summary>Attachments whose file was found in the provided local uploads source.</summary>
    public int FilesFoundLocally { get; set; }
    /// <summary>Attachments whose file is not available locally (legacy hosting dependency).</summary>
    public int FilesMissingLocally { get; set; }
    /// <summary>Distinct /wp-content/uploads/ paths referenced in post/page content.</summary>
    public int ContentUploadPathsReferenced { get; set; }
    /// <summary>Content upload paths with no matching attachment record.</summary>
    public int ContentUploadPathsUnresolved { get; set; }
    /// <summary>Content upload paths whose attachment record exists but whose file is only on the legacy host.</summary>
    public int ContentUploadPathsLegacyHosted { get; set; }
    /// <summary>Featured (_thumbnail_id) references that point at a missing attachment.</summary>
    public int BrokenFeaturedReferences { get; set; }
    /// <summary>
    /// True when media rows keep absolute bilgiotu.com URLs: serving them still
    /// depends on the legacy host until the files are migrated.
    /// </summary>
    public bool LegacyHostingDependency { get; set; }
    public List<string> MissingFileSamples { get; } = [];
    public List<string> UnresolvedContentSamples { get; } = [];
}

public sealed class WxrSeoReport
{
    public int TitlesMapped { get; set; }
    public int DescriptionsMapped { get; set; }
    public int RobotsMapped { get; set; }
    public int OgImagesMapped { get; set; }
    /// <summary>SEO provider keys seen in the export (rank_math, yoast, aioseop).</summary>
    [JsonIgnore]
    public SortedSet<string> ProvidersSeen { get; } = new(StringComparer.Ordinal);
}

/// <summary>
/// Comment import accounting. For dry runs the Imported*/PubliclyVisible
/// numbers are the plan; real runs overwrite them with actual writes.
/// </summary>
public sealed class WxrCommentsReport
{
    /// <summary>All source comment records by raw wp:comment_approved value ("1", "0", "spam", "post-trashed", ...).</summary>
    public SortedDictionary<string, int> SourceByStatus { get; } = new(StringComparer.Ordinal);

    /// <summary>All source comment records by wp:comment_type ("comment", "pingback", "trackback").</summary>
    public SortedDictionary<string, int> SourceByType { get; } = new(StringComparer.Ordinal);

    /// <summary>Source comments grouped by the post_type of the item they are nested under.</summary>
    public SortedDictionary<string, int> SourceByParentType { get; } = new(StringComparer.Ordinal);

    /// <summary>Comment rows the import created (posts only).</summary>
    public int ImportedCreated { get; set; }

    /// <summary>Comment rows the import updated in place (posts only).</summary>
    public int ImportedUpdated { get; set; }

    /// <summary>Stored comments that are publicly visible (approved, type "comment", parent post published).</summary>
    public int PubliclyVisible { get; set; }

    /// <summary>Comments attached to pages/attachments/skipped types; not importable because comments bind to posts.</summary>
    public int NotImportedUnsupportedParent { get; set; }

    /// <summary>Pingback/trackback rows stored but never listed publicly.</summary>
    public int PingbacksTrackbacksStored { get; set; }

    /// <summary>Comments with an empty author display name; stored with the "Anonim" placeholder.</summary>
    public int MissingAuthorNames { get; set; }

    /// <summary>Replies whose parent comment id is not present in this site's import and stay top-level.</summary>
    public List<WxrOrphanedReply> OrphanedReplies { get; } = [];
}

public sealed class WxrOrphanedReply
{
    public long CommentWordPressId { get; init; }
    public long ParentWordPressId { get; init; }
    public long PostWordPressId { get; init; }
}
