using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace AutoPress.Services.WordPressWxr;

/// <summary>
/// A WordPress category or tag term as exported in the WXR channel header.
/// ParentSlug is only meaningful for categories.
/// </summary>
public sealed record WxrTerm(
    long TermId,
    string Name,
    string Slug,
    string Description,
    string? ParentSlug);

/// <summary>
/// A comment nested inside a WXR item. Commenter email and IP fields from the
/// export are intentionally not parsed; they have no storage or public mapping.
/// </summary>
public sealed record WxrComment(
    long CommentId,
    long ParentCommentId,
    string AuthorName,
    string Content,
    string Approved,
    string Type,
    DateTimeOffset? DateUtc);

/// <summary>One WXR item (post, page, attachment or other post type).</summary>
public sealed class WxrItem
{
    public required long WordPressId { get; init; }
    public required string PostType { get; init; }
    public required string Status { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Link { get; init; } = string.Empty;
    public string ContentHtml { get; init; } = string.Empty;
    public string Excerpt { get; init; } = string.Empty;
    public DateTimeOffset? PublishedAtUtc { get; init; }
    public DateTimeOffset? ModifiedAtUtc { get; init; }
    public string Slug { get; init; } = string.Empty;
    public long ParentWordPressId { get; init; }
    public string Password { get; init; } = string.Empty;
    public List<string> CategorySlugs { get; init; } = [];
    public List<string> TagSlugs { get; init; } = [];
    public Dictionary<string, string> Meta { get; init; } = new(StringComparer.Ordinal);
    public string? AttachmentUrl { get; init; }

    /// <summary>wp:comment children of this item in export order.</summary>
    public List<WxrComment> Comments { get; init; } = [];

    public string? MetaValue(string key)
        => Meta.TryGetValue(key, out var value) ? value : null;
}

/// <summary>Parsed subset of a WordPress WXR export that the importer can map.</summary>
public sealed class WxrDocument
{
    public string BaseSiteUrl { get; init; } = string.Empty;
    public string BaseLink { get; init; } = string.Empty;
    public List<WxrTerm> Categories { get; init; } = [];
    public List<WxrTerm> Tags { get; init; } = [];
    public List<WxrItem> Items { get; init; } = [];
}

/// <summary>
/// Reads a WordPress WXR 1.2 export from a local file without any network access.
/// Any DTD is ignored and only the structures the importer maps are extracted.
/// </summary>
public static class WordPressWxrParser
{
    private static readonly XNamespace Wp = "http://wordpress.org/export/1.2/";
    private static readonly XNamespace ContentNs = "http://purl.org/rss/1.0/modules/content/";

    public static WxrDocument Parse(string xmlPath)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Ignore,
            XmlResolver = null
        };

        using var reader = XmlReader.Create(xmlPath, settings);
        var document = XDocument.Load(reader);
        var channel = document.Root?.Element("channel")
            ?? throw new InvalidDataException("The file is not a WXR export: the <channel> element is missing.");

        var result = new WxrDocument
        {
            BaseSiteUrl = ElementValue(channel, Wp + "base_site_url") ?? string.Empty,
            BaseLink = ElementValue(channel, Wp + "base_link") ?? string.Empty
        };

        foreach (var category in channel.Elements(Wp + "category"))
        {
            result.Categories.Add(new WxrTerm(
                // Modern WXR exports use wp:term_id; older ones use wp:category_id.
                TermId: ParseLong(ElementValue(category, Wp + "term_id") ?? ElementValue(category, Wp + "category_id")),
                Name: ElementValue(category, Wp + "cat_name") ?? string.Empty,
                Slug: ElementValue(category, Wp + "category_nicename") ?? string.Empty,
                Description: ElementValue(category, Wp + "category_description") ?? string.Empty,
                ParentSlug: EmptyToNull(ElementValue(category, Wp + "category_parent"))));
        }

        foreach (var tag in channel.Elements(Wp + "tag"))
        {
            result.Tags.Add(new WxrTerm(
                // Modern WXR exports use wp:term_id; older ones use wp:tag_id.
                TermId: ParseLong(ElementValue(tag, Wp + "term_id") ?? ElementValue(tag, Wp + "tag_id")),
                Name: ElementValue(tag, Wp + "tag_name") ?? string.Empty,
                Slug: ElementValue(tag, Wp + "tag_slug") ?? string.Empty,
                Description: ElementValue(tag, Wp + "tag_description") ?? string.Empty,
                ParentSlug: null));
        }

        foreach (var item in channel.Elements("item"))
        {
            var wxrItem = new WxrItem
            {
                WordPressId = ParseLong(ElementValue(item, Wp + "post_id")),
                PostType = ElementValue(item, Wp + "post_type") ?? string.Empty,
                Status = ElementValue(item, Wp + "status") ?? string.Empty,
                Title = ElementValue(item, "title") ?? string.Empty,
                Link = ElementValue(item, "link") ?? string.Empty,
                ContentHtml = ElementValue(item, ContentNs + "encoded") ?? string.Empty,
                Excerpt = ElementValue(item, "description") ?? string.Empty,
                PublishedAtUtc = ParseWxrDate(ElementValue(item, Wp + "post_date_gmt")),
                ModifiedAtUtc = ParseWxrDate(ElementValue(item, Wp + "post_modified_gmt")),
                Slug = ElementValue(item, Wp + "post_name") ?? string.Empty,
                ParentWordPressId = ParseLong(ElementValue(item, Wp + "post_parent")),
                Password = ElementValue(item, Wp + "post_password") ?? string.Empty,
                AttachmentUrl = ElementValue(item, Wp + "attachment_url")
            };

            foreach (var category in item.Elements("category"))
            {
                var domain = category.Attribute("domain")?.Value;
                var slug = category.Attribute("nicename")?.Value;
                if (string.IsNullOrWhiteSpace(slug))
                {
                    continue;
                }

                if (domain == "category")
                {
                    wxrItem.CategorySlugs.Add(slug);
                }
                else if (domain == "post_tag")
                {
                    wxrItem.TagSlugs.Add(slug);
                }
            }

            foreach (var postMeta in item.Elements(Wp + "postmeta"))
            {
                var key = ElementValue(postMeta, Wp + "meta_key");
                if (string.IsNullOrWhiteSpace(key))
                {
                    continue;
                }

                wxrItem.Meta[key] = (ElementValue(postMeta, Wp + "meta_value") ?? string.Empty).Trim();
            }

            foreach (var comment in item.Elements(Wp + "comment"))
            {
                // wp:comment_author_email and wp:comment_author_IP are never read.
                var type = ElementValue(comment, Wp + "comment_type");
                wxrItem.Comments.Add(new WxrComment(
                    CommentId: ParseLong(ElementValue(comment, Wp + "comment_id")),
                    ParentCommentId: ParseLong(ElementValue(comment, Wp + "comment_parent")),
                    AuthorName: ElementValue(comment, Wp + "comment_author") ?? string.Empty,
                    Content: ElementValue(comment, Wp + "comment_content") ?? string.Empty,
                    Approved: ElementValue(comment, Wp + "comment_approved") ?? string.Empty,
                    Type: string.IsNullOrWhiteSpace(type) ? "comment" : type,
                    DateUtc: ParseWxrDate(ElementValue(comment, Wp + "comment_date_gmt")) ??
                        ParseWxrDate(ElementValue(comment, Wp + "comment_date"))));
            }

            result.Items.Add(wxrItem);
        }

        return result;
    }

    private static string? ElementValue(XElement parent, XName name)
    {
        var element = parent.Element(name);
        return element?.Value.Trim();
    }

    private static string? EmptyToNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value;

    private static long ParseLong(string? value)
        => long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;

    /// <summary>WXR stores GMT database timestamps as "yyyy-MM-dd HH:mm:ss".</summary>
    public static DateTimeOffset? ParseWxrDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (DateTimeOffset.TryParseExact(
                value.Trim(),
                "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            return parsed.ToUniversalTime();
        }

        if (DateTimeOffset.TryParse(
                value.Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var fallback))
        {
            return fallback.ToUniversalTime();
        }

        return null;
    }
}
