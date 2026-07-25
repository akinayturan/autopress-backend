using AutoPress.Models.Posts;
using AutoPress.Api.Server.Utils;
using AutoPress.Services;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Route("api/posts")]
public sealed class PostsController(PostService posts) : ControllerBase
{
    [HttpGet]
    public async Task<Pagination<PostDto>> List(
        [FromQuery] string? category,
        [FromQuery] string? tag,
        [FromQuery] bool publishedOnly,
        [FromQuery] string? postType,
        [FromQuery] bool includeContent,
        [FromQuery] int? take,
        CancellationToken cancellationToken)
    {
        var data = await posts.ListAsync(category, tag, publishedOnly, postType, includeContent, take, cancellationToken);
        return this.Paginate(data);
    }

    [HttpGet("count")]
    public async Task<PostCountDto> Count(
        [FromQuery] bool publishedOnly,
        [FromQuery] string? postType,
        CancellationToken cancellationToken)
        => new()
        {
            Count = await posts.CountAsync(
                publishedOnly: publishedOnly,
                postType: string.IsNullOrWhiteSpace(postType) ? "post" : postType,
                cancellationToken)
        };

    [HttpGet("recent")]
    public Task<List<PostDto>> Recent(
        [FromQuery] int take,
        CancellationToken cancellationToken)
        => posts.RecentAsync(take <= 0 ? 5 : take, cancellationToken);

    [HttpGet("archives")]
    public Task<List<PostArchiveDto>> Archives(
        [FromQuery] int take,
        CancellationToken cancellationToken)
        => posts.ArchivesAsync(take <= 0 ? 12 : take, cancellationToken);

    [HttpGet("{slug}/adjacent")]
    public async Task<ActionResult<AdjacentPostsDto>> Adjacent(
        string slug,
        CancellationToken cancellationToken)
    {
        var adjacent = await posts.AdjacentAsync(slug, cancellationToken);
        return adjacent is null ? NotFound() : Ok(adjacent);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<PostDto>> Get(long id, CancellationToken cancellationToken)
    {
        var post = await posts.FindByIdAsync(id, cancellationToken);
        return post is null ? NotFound() : Ok(post);
    }

    [HttpGet("{slug}")]
    public async Task<ActionResult<PostDto>> Get(string slug, CancellationToken cancellationToken)
    {
        var post = await posts.FindBySlugAsync(slug, cancellationToken: cancellationToken);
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
