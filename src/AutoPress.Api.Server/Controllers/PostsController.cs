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
