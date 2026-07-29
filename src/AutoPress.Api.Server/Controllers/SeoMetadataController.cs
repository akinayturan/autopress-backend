using AutoPress.Api.Server.Utils;
using AutoPress.Models.Seo;
using AutoPress.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/seo-metadata")]
public sealed class SeoMetadataController(SeoMetadataService seoMetadata) : ControllerBase
{
    [HttpGet]
    public async Task<Pagination<SeoMetadataDto>> List(
        [FromQuery] long? websiteId,
        [FromQuery] string? entityType,
        [FromQuery] long? entityId,
        [FromQuery] long? languageId,
        [FromQuery] string? languageCode,
        CancellationToken cancellationToken)
        => this.Paginate(await seoMetadata.ListAsync(websiteId, entityType, entityId, languageId, languageCode, cancellationToken));

    [HttpGet("{id:long}")]
    public async Task<ActionResult<SeoMetadataDto>> Get(long id, CancellationToken cancellationToken)
    {
        var metadata = await seoMetadata.FindAsync(id, cancellationToken);
        return metadata is null ? NotFound() : Ok(metadata);
    }

    [HttpPost]
    public async Task<ActionResult<SeoMetadataDto>> Create([FromBody] UpsertSeoMetadataRequest request, CancellationToken cancellationToken)
    {
        var metadata = await seoMetadata.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = metadata.Id }, metadata);
    }

    [HttpPut("{id:long}")]
    [HttpPatch("{id:long}")]
    public async Task<ActionResult<SeoMetadataDto>> Update(long id, [FromBody] UpsertSeoMetadataRequest request, CancellationToken cancellationToken)
    {
        var metadata = await seoMetadata.UpdateAsync(id, request, cancellationToken);
        return metadata is null ? NotFound() : Ok(metadata);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var deleted = await seoMetadata.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
