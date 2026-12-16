using AutoPress.Models.Pages;
using AutoPress.Services;
using AutoPress.Api.Server.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/pages")]
public sealed class PagesController(PageService pages) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<Pagination<PageDto>> List(
        [FromQuery] bool publishedOnly,
        [FromQuery] bool includeContent,
        [FromQuery] long? websiteId,
        CancellationToken cancellationToken)
    {
        // Anonymous callers never receive non-public pages regardless of query parameters.
        if (!this.IsAdminRequest())
        {
            publishedOnly = true;
        }

        var data = await pages.ListAsync(publishedOnly, includeContent, websiteId, cancellationToken: cancellationToken);
        return this.Paginate(data);
    }

    [HttpGet("{slug}")]
    [AllowAnonymous]
    public async Task<ActionResult<PageDto>> GetBySlug(string slug, [FromQuery] long? websiteId, CancellationToken cancellationToken)
    {
        var page = await pages.FindBySlugAsync(slug, websiteId, requirePublished: !this.IsAdminRequest(), cancellationToken: cancellationToken);
        return page is null ? NotFound() : Ok(page);
    }

    [HttpGet("{id:long}")]
    [AllowAnonymous]
    public async Task<ActionResult<PageDto>> GetById(long id, [FromQuery] long? websiteId, CancellationToken cancellationToken)
    {
        var page = await pages.FindByIdAsync(id, websiteId, requirePublished: !this.IsAdminRequest(), cancellationToken: cancellationToken);
        return page is null ? NotFound() : Ok(page);
    }

    [HttpPost]
    public async Task<ActionResult<PageDto>> Create(
        [FromBody] UpsertPageRequest request,
        CancellationToken cancellationToken)
    {
        var page = await pages.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetBySlug), new { slug = page.Slug }, page);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<PageDto>> Update(
        long id,
        [FromBody] UpsertPageRequest request,
        CancellationToken cancellationToken)
    {
        var page = await pages.UpdateAsync(id, request, cancellationToken);
        return page is null ? NotFound() : Ok(page);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var deleted = await pages.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
