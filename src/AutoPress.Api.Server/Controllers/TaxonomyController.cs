using AutoPress.Models.Taxonomy;
using AutoPress.Services;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Route("api/taxonomy")]
public sealed class TaxonomyController(TaxonomyService taxonomy) : ControllerBase
{
    [HttpGet("categories")]
    public Task<List<CategoryDto>> Categories(CancellationToken cancellationToken)
        => taxonomy.ListCategoriesAsync(cancellationToken);

    [HttpGet("tags")]
    public Task<List<TagDto>> Tags(CancellationToken cancellationToken)
        => taxonomy.ListTagsAsync(cancellationToken);
}
