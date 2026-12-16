using System.Net;
using System.Text.RegularExpressions;
using AutoPress.Models.Comments;
using AutoPress.Models.Pages;
using AutoPress.Models.Posts;
using AutoPress.Models.Sites;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Services;

/// <summary>
/// Site-scoped public read contract for anonymous frontends (e.g. the Bilgiotu Astro site).
/// The site is resolved strictly by its site key on the server; there is no fallback to the
/// default website. Public visibility (published or due-scheduled content) is always enforced
/// here on the server - callers cannot widen it with publishedOnly/status parameters.
/// </summary>
public sealed partial class PublicSiteService(
    AppDbContext db,
    WebsiteService websites,
    PostService posts,
    PageService pages)
{
    /// <summary>
    /// Resolves the site key to an active website id, or null when the key is
    /// missing or the website is inactive. Never falls back to the default website.
    /// </summary>
    public Task<long?> ResolveSiteIdAsync(string siteKey, CancellationToken cancellationToken = default)
        => websites.ResolveActiveIdByKeyAsync(siteKey, cancellationToken);

    public Task<IQueryable<PostDto>> PostsQueryAsync(
        long siteId,
        string? category = null,
        string? tag = null,
        string? archive = null,
        bool includeContent = false,
        CancellationToken cancellationToken = default)
        => posts.ListQueryAsync(
            category: category,
            tag: tag,
            publishedOnly: true,
            postType: "post",
            status: null,
            includeContent: includeContent,
            includeTaxonomies: true,
            websiteId: siteId,
            cancellationToken: cancellationToken);

    public async Task<PostDto?> FindPostBySlugAsync(
        long siteId,
        string slug,
        CancellationToken cancellationToken = default)
        => await posts.FindBySlugAsync(slug, postType: "post", websiteId: siteId, cancellationToken: cancellationToken);

    public Task<PostDto?> FindPostByIdAsync(
        long siteId,
        long id,
        CancellationToken cancellationToken = default)
        => posts.FindByIdAsync(id, siteId, requirePublished: true, cancellationToken: cancellationToken);

    public async Task<int> CountPostsAsync(
        long siteId,
        string? category = null,
        string? tag = null,
        CancellationToken cancellationToken = default)
    {
        var query = await PostsQueryAsync(siteId, category, tag, cancellationToken: cancellationToken);
        return await query.CountAsync(cancellationToken);
    }

    public Task<IQueryable<PostDto>> SearchPostsQueryAsync(
        long siteId,
        string search,
        CancellationToken cancellationToken = default)
        => posts.ListQueryAsync(
            publishedOnly: true,
            postType: "post",
            status: null,
            includeContent: false,
            includeTaxonomies: false,
            search: search,
            websiteId: siteId,
            cancellationToken: cancellationToken);

    public Task<List<PostDto>> RecentPostsAsync(
        long siteId,
        int take,
        CancellationToken cancellationToken = default)
        => posts.RecentAsync(take, siteId, cancellationToken);

    public Task<List<PostArchiveDto>> ArchivesAsync(
        long siteId,
        int take,
        CancellationToken cancellationToken = default)
        => posts.ArchivesAsync(take, siteId, cancellationToken);

    public async Task<List<PageDto>> ListPagesAsync(
        long siteId,
        bool includeContent = false,
        bool includeNoindex = false,
        CancellationToken cancellationToken = default)
        => await pages.ListAsync(publishedOnly: true, includeContent: includeContent, websiteId: siteId, includeNoindex: includeNoindex, cancellationToken: cancellationToken);

    public Task<PageDto?> FindPageBySlugAsync(
        long siteId,
        string slug,
        CancellationToken cancellationToken = default)
        => pages.FindBySlugAsync(slug, siteId, requirePublished: true, cancellationToken: cancellationToken);

    public async Task<List<PublicCategoryDto>> ListCategoriesAsync(
        long siteId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        return await db.Categories
            .AsNoTracking()
            .Where(category => category.WebsiteId == siteId)
            .OrderBy(category => category.TitleTr ?? category.TitleEn ?? category.TitlePt)
            .Select(category => new PublicCategoryDto
            {
                Id = category.Id,
                Slug = category.Slug,
                TitleTr = category.TitleTr,
                TitleEn = category.TitleEn,
                TitlePt = category.TitlePt,
                Description = category.ContentTr,
                ParentSlug = category.Parent != null ? category.Parent.Slug : null,
                PublishedPostCount = category.Posts.Count(link =>
                    link.Post.WebsiteId == siteId &&
                    link.Post.PostType == "post" &&
                    (link.Post.Status == PostStatus.Published ||
                     (link.Post.Status == PostStatus.Scheduled && link.Post.PublishedAt <= now)))
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<List<PublicTagDto>> ListTagsAsync(
        long siteId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        return await db.Tags
            .AsNoTracking()
            .Where(tag => tag.WebsiteId == siteId)
            .OrderBy(tag => tag.Name)
            .Select(tag => new PublicTagDto
            {
                Id = tag.Id,
                Slug = tag.Slug,
                Name = tag.Name,
                Description = tag.Description,
                PublishedPostCount = tag.Posts.Count(link =>
                    link.Post.WebsiteId == siteId &&
                    link.Post.PostType == "post" &&
                    (link.Post.Status == PostStatus.Published ||
                     (link.Post.Status == PostStatus.Scheduled && link.Post.PublishedAt <= now)))
            })
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Publicly visible comments of the site: approved records of type
    /// "comment" whose parent post is published (or due-scheduled) on the same
    /// site. Pending, spam, trashed, unrecognized, pingback/trackback records
    /// and comments on non-public posts are never returned.
    /// </summary>
    public IQueryable<PublicCommentDto> PublicCommentsQuery(long siteId, long? postId = null)
    {
        var now = DateTimeOffset.UtcNow;
        var query = db.Comments
            .AsNoTracking()
            .Where(comment => comment.WebsiteId == siteId &&
                comment.Status == CommentStatus.Approved &&
                comment.CommentType == "comment" &&
                comment.Post.WebsiteId == siteId &&
                comment.Post.PostType == "post" &&
                (comment.Post.Status == PostStatus.Published ||
                    (comment.Post.Status == PostStatus.Scheduled && comment.Post.PublishedAt <= now)));

        if (postId is not null)
        {
            query = query.Where(comment => comment.PostId == postId.Value);
        }

        return query
            .OrderBy(comment => comment.CreatedAt)
            .ThenBy(comment => comment.Id)
            .Select(comment => new PublicCommentDto
            {
                Id = comment.Id,
                PostId = comment.PostId,
                PostSlug = comment.Post.Slug,
                ParentCommentId = comment.ParentCommentId,
                AuthorName = comment.AuthorName,
                Content = comment.Content,
                PublishedAt = comment.CreatedAt
            });
    }

    /// <summary>Strips HTML from comment bodies of a materialized page before serving.</summary>
    public static List<PublicCommentDto> SanitizeComments(IEnumerable<PublicCommentDto> comments)
        => [.. comments.Select(comment => comment with { Content = SanitizeCommentContent(comment.Content) })];

    /// <summary>
    /// Comment bodies become plain text: script/style blocks are removed whole,
    /// any other HTML tag is stripped (also one revealed by entity decoding);
    /// the frontend HTML-escapes the result before rendering.
    /// </summary>
    public static string SanitizeCommentContent(string? content)
    {
        if (string.IsNullOrEmpty(content))
        {
            return string.Empty;
        }

        var text = CommentDangerousBlockRegex().Replace(content, string.Empty);
        text = CommentHtmlTagRegex().Replace(text, string.Empty);
        text = WebUtility.HtmlDecode(text);
        text = CommentDangerousBlockRegex().Replace(text, string.Empty);
        text = CommentHtmlTagRegex().Replace(text, string.Empty);
        return text.Trim();
    }

    [GeneratedRegex(@"(?is)<(script|style)[^>]*>.*?</(script|style)>")]
    private static partial Regex CommentDangerousBlockRegex();

    [GeneratedRegex(@"<[^>]*>")]
    private static partial Regex CommentHtmlTagRegex();

    public Task<List<PostDto>> EnrichAsync(
        IEnumerable<PostDto> source,
        string? languageCode = null,
        CancellationToken cancellationToken = default)
        => posts.EnrichSeoMetadataAsync(source, languageCode, cancellationToken);
}
