using AutoPress.Api.Server.Utils;
using AutoPress.Models.Taxonomy;
using AutoPress.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/tags")]
public sealed class TagsController(TaxonomyService taxonomy) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<Pagination<TagDto>> List([FromQuery] long? websiteId, CancellationToken cancellationToken)
    {
        var data = await taxonomy.ListTagsAsync(websiteId, cancellationToken);
        return this.Paginate(data);
    }

    [HttpGet("{id:long}")]
    [AllowAnonymous]
    public async Task<ActionResult<TagDto>> Get(long id, CancellationToken cancellationToken)
    {
        var tag = await taxonomy.FindTagAsync(id, cancellationToken);
        return tag is null ? NotFound() : Ok(tag);
    }

    [HttpPost]
    [HttpPut]
    public async Task<ActionResult<TagDto>> Create(
        [FromBody] UpsertTagRequest request,
        CancellationToken cancellationToken)
    {
        var tag = await taxonomy.CreateTagAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = tag.Id }, tag);
    }

    [HttpPut("{id:long}")]
    [HttpPatch("{id:long}")]
    public async Task<ActionResult<TagDto>> Update(
        long id,
        [FromBody] UpsertTagRequest request,
        CancellationToken cancellationToken)
    {
        var tag = await taxonomy.UpdateTagAsync(id, request, cancellationToken);
        return tag is null ? NotFound() : Ok(tag);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var deleted = await taxonomy.DeleteTagAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
