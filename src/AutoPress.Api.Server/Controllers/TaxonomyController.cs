using AutoPress.Models.Taxonomy;
using AutoPress.Services;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Route("api/taxonomy")]
public sealed class TaxonomyController(TaxonomyService taxonomy) : ControllerBase
{
    [HttpGet("categories")]
    public Task<List<CategoryDto>> Categories([FromQuery] long? websiteId, CancellationToken cancellationToken)
        => taxonomy.ListCategoriesAsync(websiteId, cancellationToken);

    [HttpGet("tags")]
    public Task<List<TagDto>> Tags([FromQuery] long? websiteId, CancellationToken cancellationToken)
        => taxonomy.ListTagsAsync(websiteId, cancellationToken);
}
