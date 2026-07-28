using AutoPress.Models.Posts;
using AutoPress.Api.Server.Utils;
using AutoPress.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/posts")]
public sealed class PostsController(PostService posts) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<Pagination<PostDto>> List(
        [FromQuery] string? category,
        [FromQuery] string? tag,
        [FromQuery] bool publishedOnly,
        [FromQuery] string? postType,
        [FromQuery] PostStatus? status,
        [FromQuery] DateOnly? publishedDate,
        [FromQuery] bool includeContent,
        [FromQuery] int? take,
        [FromQuery] long? websiteId,
        CancellationToken cancellationToken)
    {
        var data = await posts.ListAsync(category, tag, publishedOnly, postType, status, publishedDate, includeContent, take, websiteId, cancellationToken);
        return this.Paginate(data);
    }

    [HttpGet("count")]
    [AllowAnonymous]
    public async Task<PostCountDto> Count(
        [FromQuery] bool publishedOnly,
        [FromQuery] string? postType,
        [FromQuery] long? websiteId,
        CancellationToken cancellationToken)
        => new()
        {
            Count = await posts.CountAsync(
                publishedOnly: publishedOnly,
                postType: string.IsNullOrWhiteSpace(postType) ? "post" : postType,
                websiteId: websiteId,
                cancellationToken: cancellationToken)
        };

    [HttpGet("recent")]
    [AllowAnonymous]
    public Task<List<PostDto>> Recent(
        [FromQuery] int take,
        [FromQuery] long? websiteId,
        CancellationToken cancellationToken)
        => posts.RecentAsync(take <= 0 ? 5 : take, websiteId, cancellationToken);

    [HttpGet("archives")]
    [AllowAnonymous]
    public Task<List<PostArchiveDto>> Archives(
        [FromQuery] int take,
        [FromQuery] long? websiteId,
        CancellationToken cancellationToken)
        => posts.ArchivesAsync(take <= 0 ? 12 : take, websiteId, cancellationToken);

    [HttpGet("{slug}/adjacent")]
    [AllowAnonymous]
    public async Task<ActionResult<AdjacentPostsDto>> Adjacent(
        string slug,
        [FromQuery] long? websiteId,
        CancellationToken cancellationToken)
    {
        var adjacent = await posts.AdjacentAsync(slug, websiteId, cancellationToken);
        return adjacent is null ? NotFound() : Ok(adjacent);
    }

    [HttpGet("{id:long}")]
    [AllowAnonymous]
    public async Task<ActionResult<PostDto>> Get(long id, [FromQuery] long? websiteId, CancellationToken cancellationToken)
    {
        var post = await posts.FindByIdAsync(id, websiteId, cancellationToken);
        return post is null ? NotFound() : Ok(post);
    }

    [HttpGet("{slug}")]
    [AllowAnonymous]
    public async Task<ActionResult<PostDto>> Get(string slug, [FromQuery] long? websiteId, CancellationToken cancellationToken)
    {
        var post = await posts.FindBySlugAsync(slug, websiteId: websiteId, cancellationToken: cancellationToken);
        return post is null ? NotFound() : Ok(post);
    }

    [HttpPost]
    public async Task<ActionResult<PostDto>> Create(
        [FromBody] UpsertPostRequest request,
        CancellationToken cancellationToken)
    {
        var post = await posts.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { slug = post.Slug }, post);
    }

    [HttpPut("{id:long}")]
    [HttpPatch("{id:long}")]
    public async Task<ActionResult<PostDto>> Update(
        long id,
        [FromBody] UpsertPostRequest request,
        CancellationToken cancellationToken)
    {
        var post = await posts.UpdateAsync(id, request, cancellationToken);
        return post is null ? NotFound() : Ok(post);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var deleted = await posts.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
