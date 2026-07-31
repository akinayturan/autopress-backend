using AutoPress.Api.Server.Utils;
using AutoPress.Models.Websites;
using AutoPress.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/websites")]
public sealed class WebsitesController(WebsiteService websites) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<Pagination<WebsiteDto>> List(CancellationToken cancellationToken)
        => this.Paginate(await websites.ListAsync(cancellationToken));

    [HttpGet("{id:long}")]
    [AllowAnonymous]
    public async Task<ActionResult<WebsiteDto>> Get(long id, CancellationToken cancellationToken)
    {
        var website = await websites.FindAsync(id, cancellationToken);
        return website is null ? NotFound() : Ok(website);
    }

    [HttpGet("default")]
    [AllowAnonymous]
    public async Task<ActionResult<WebsiteDto>> GetDefault(CancellationToken cancellationToken)
    {
        var website = await websites.FindDefaultAsync(cancellationToken);
        return website is null ? NotFound() : Ok(website);
    }

    [HttpGet("slug/{slug}")]
    [AllowAnonymous]
    public async Task<ActionResult<WebsiteDto>> GetBySlug(string slug, CancellationToken cancellationToken)
    {
        var website = await websites.FindBySlugAsync(slug, cancellationToken);
        return website is null ? NotFound() : Ok(website);
    }

    [HttpPost]
    public async Task<ActionResult<WebsiteDto>> Create([FromBody] UpsertWebsiteRequest request, CancellationToken cancellationToken)
    {
        var website = await websites.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = website.Id }, website);
    }

    [HttpPut("{id:long}")]
    [HttpPatch("{id:long}")]
    public async Task<ActionResult<WebsiteDto>> Update(long id, [FromBody] UpsertWebsiteRequest request, CancellationToken cancellationToken)
    {
        var website = await websites.UpdateAsync(id, request, cancellationToken);
        return website is null ? NotFound() : Ok(website);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var deleted = await websites.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
