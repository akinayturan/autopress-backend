using AutoPress.Api.Server.Utils;
using AutoPress.Models.Taxonomy;
using AutoPress.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/categories")]
public sealed class CategoriesController(TaxonomyService taxonomy) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<Pagination<CategoryDto>> List([FromQuery] long? websiteId, CancellationToken cancellationToken)
    {
        var data = await taxonomy.ListCategoriesAsync(websiteId, cancellationToken);
        return this.Paginate(data);
    }

    [HttpGet("{id:long}")]
    [AllowAnonymous]
    public async Task<ActionResult<CategoryDto>> Get(long id, CancellationToken cancellationToken)
    {
        var category = await taxonomy.FindCategoryAsync(id, cancellationToken);
        return category is null ? NotFound() : Ok(category);
    }

    [HttpPost]
    [HttpPut]
    public async Task<ActionResult<CategoryDto>> Create(
        [FromBody] UpsertCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var category = await taxonomy.CreateCategoryAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = category.Id }, category);
    }

    [HttpPut("{id:long}")]
    [HttpPatch("{id:long}")]
    public async Task<ActionResult<CategoryDto>> Update(
        long id,
        [FromBody] UpsertCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var category = await taxonomy.UpdateCategoryAsync(id, request, cancellationToken);
        return category is null ? NotFound() : Ok(category);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var deleted = await taxonomy.DeleteCategoryAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
