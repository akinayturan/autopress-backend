using AutoPress.Api.Server.Utils;
using AutoPress.Models.Pages;
using AutoPress.Models.Posts;
using AutoPress.Models.Sites;
using AutoPress.Models.Websites;
using AutoPress.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

/// <summary>
/// Explicit site-scoped public read contract for anonymous frontends.
/// The site key in the route is resolved on the server and public visibility is
/// enforced on the server for every route. A missing or invalid site key returns
/// 404 and never falls back to the default website.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/sites/{siteKey}")]
public sealed class PublicSiteController(
    PublicSiteService siteContent,
    WebsiteService websites) : ControllerBase
{
    private async Task<long?> ResolveSiteIdAsync(string siteKey, CancellationToken cancellationToken)
        => await siteContent.ResolveSiteIdAsync(siteKey, cancellationToken);

    [HttpGet("")]
    public async Task<ActionResult<WebsiteDto>> Site(string siteKey, CancellationToken cancellationToken)
    {
        var siteId = await ResolveSiteIdAsync(siteKey, cancellationToken);
        if (siteId is null)
        {
            return NotFound();
        }

        var site = await websites.FindAsync(siteId.Value, cancellationToken);
        return site is null ? NotFound() : Ok(site);
    }

    [HttpGet("posts")]
    public async Task<ActionResult<Pagination<PostDto>>> Posts(
        string siteKey,
        [FromQuery] string? category,
        [FromQuery] string? tag,
        [FromQuery] string? archive,
        [FromQuery] bool includeContent,
        CancellationToken cancellationToken)
    {
        var siteId = await ResolveSiteIdAsync(siteKey, cancellationToken);
        if (siteId is null)
        {
            return NotFound();
        }

        var query = await siteContent.PostsQueryAsync(
            siteId.Value,
            category: category,
            tag: tag,
            archive: archive,
            includeContent: includeContent,
            cancellationToken: cancellationToken);
        var page = await this.Paginate(query, orderSupported: false, cancellationToken);
        return Ok(page with { data = await siteContent.EnrichAsync(page.data, cancellationToken: cancellationToken) });
    }

    [HttpGet("posts/count")]
    public async Task<ActionResult<PostCountDto>> PostCount(
        string siteKey,
        [FromQuery] string? category,
        [FromQuery] string? tag,
        CancellationToken cancellationToken)
    {
        var siteId = await ResolveSiteIdAsync(siteKey, cancellationToken);
        if (siteId is null)
        {
            return NotFound();
        }

        return Ok(new PostCountDto
        {
            Count = await siteContent.CountPostsAsync(siteId.Value, category, tag, cancellationToken)
        });
    }

    [HttpGet("posts/search")]
    public async Task<ActionResult<Pagination<PostDto>>> PostSearch(
        string siteKey,
        [FromQuery] string? q,
        CancellationToken cancellationToken)
    {
        var siteId = await ResolveSiteIdAsync(siteKey, cancellationToken);
        if (siteId is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(q))
        {
            return Ok(new Pagination<PostDto>
            {
                currentPage = 1,
                pageCount = 0,
                itemCount = 0,
                data = []
            });
        }

        var query = await siteContent.SearchPostsQueryAsync(siteId.Value, q, cancellationToken);
        var page = await this.Paginate(query, orderSupported: false, cancellationToken);
        return Ok(page with { data = await siteContent.EnrichAsync(page.data, cancellationToken: cancellationToken) });
    }

    [HttpGet("posts/by")]
    public async Task<ActionResult<PostDto>> PostBy(
        string siteKey,
        [FromQuery] string? slug,
        [FromQuery] long? id,
        CancellationToken cancellationToken)
    {
        var siteId = await ResolveSiteIdAsync(siteKey, cancellationToken);
        if (siteId is null)
        {
            return NotFound();
        }

        var post = !string.IsNullOrWhiteSpace(slug)
            ? await siteContent.FindPostBySlugAsync(siteId.Value, slug, cancellationToken)
            : id is not null
                ? await siteContent.FindPostByIdAsync(siteId.Value, id.Value, cancellationToken)
                : null;

        return post is null ? NotFound() : Ok(post);
    }

    [HttpGet("posts/recent")]
    public async Task<ActionResult<List<PostDto>>> RecentPosts(
        string siteKey,
        [FromQuery] int take,
        CancellationToken cancellationToken)
    {
        var siteId = await ResolveSiteIdAsync(siteKey, cancellationToken);
        if (siteId is null)
        {
            return NotFound();
        }

        return Ok(await siteContent.RecentPostsAsync(siteId.Value, take <= 0 ? 5 : take, cancellationToken));
    }

    [HttpGet("posts/archives")]
    public async Task<ActionResult<List<PostArchiveDto>>> Archives(
        string siteKey,
        [FromQuery] int take,
        CancellationToken cancellationToken)
    {
        var siteId = await ResolveSiteIdAsync(siteKey, cancellationToken);
        if (siteId is null)
        {
            return NotFound();
        }

        return Ok(await siteContent.ArchivesAsync(siteId.Value, take <= 0 ? 12 : take, cancellationToken));
    }

    [HttpGet("pages")]
    public async Task<ActionResult<Pagination<PageDto>>> Pages(
        string siteKey,
        [FromQuery] bool includeContent,
        [FromQuery] bool includeNoindex,
        CancellationToken cancellationToken)
    {
        var siteId = await ResolveSiteIdAsync(siteKey, cancellationToken);
        if (siteId is null)
        {
            return NotFound();
        }

        var data = await siteContent.ListPagesAsync(siteId.Value, includeContent, includeNoindex, cancellationToken);
        return Ok(this.Paginate(data, orderSupported: false));
    }

    [HttpGet("pages/by")]
    public async Task<ActionResult<PageDto>> PageBy(
        string siteKey,
        [FromQuery] string slug,
        CancellationToken cancellationToken)
    {
        var siteId = await ResolveSiteIdAsync(siteKey, cancellationToken);
        if (siteId is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(slug))
        {
            return NotFound();
        }

        var page = await siteContent.FindPageBySlugAsync(siteId.Value, slug, cancellationToken);
        return page is null ? NotFound() : Ok(page);
    }

    [HttpGet("categories")]
    public async Task<ActionResult<List<PublicCategoryDto>>> Categories(
        string siteKey,
        CancellationToken cancellationToken)
    {
        var siteId = await ResolveSiteIdAsync(siteKey, cancellationToken);
        if (siteId is null)
        {
            return NotFound();
        }

        return Ok(await siteContent.ListCategoriesAsync(siteId.Value, cancellationToken));
    }

    [HttpGet("tags")]
    public async Task<ActionResult<List<PublicTagDto>>> Tags(
        string siteKey,
        CancellationToken cancellationToken)
    {
        var siteId = await ResolveSiteIdAsync(siteKey, cancellationToken);
        if (siteId is null)
        {
            return NotFound();
        }

        return Ok(await siteContent.ListTagsAsync(siteId.Value, cancellationToken));
    }

    /// <summary>
    /// Approved comments of publicly visible posts. With postId the post's
    /// public visibility is enforced first: unknown, non-public or foreign
    /// posts return 404 instead of leaking through the comment lookup.
    /// </summary>
    [HttpGet("comments")]
    public async Task<ActionResult<Pagination<PublicCommentDto>>> Comments(
        string siteKey,
        [FromQuery] long? postId,
        CancellationToken cancellationToken)
    {
        var siteId = await ResolveSiteIdAsync(siteKey, cancellationToken);
        if (siteId is null)
        {
            return NotFound();
        }

        IQueryable<PublicCommentDto> query;
        if (postId is not null)
        {
            var post = await siteContent.FindPostByIdAsync(siteId.Value, postId.Value, cancellationToken);
            if (post is null)
            {
                return NotFound();
            }

            query = siteContent.PublicCommentsQuery(siteId.Value, postId.Value);
        }
        else
        {
            query = siteContent.PublicCommentsQuery(siteId.Value);
        }

        var page = await this.Paginate(query, orderSupported: false, cancellationToken);
        return Ok(page with { data = PublicSiteService.SanitizeComments(page.data) });
    }

    /// <summary>
    /// Accepting new comments is intentionally not part of this contract; the
    /// generated site is static and comment submission stays disabled.
    /// </summary>
    [HttpPost("comments")]
    public IActionResult SubmitComment(string siteKey)
        => StatusCode(StatusCodes.Status501NotImplemented,
            new { error = "Yorum gönderme bu kapsamda etkin değildir." });
}
