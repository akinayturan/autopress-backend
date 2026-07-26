using AutoPress.Api.Server.Utils;
using AutoPress.Models.Prompts;
using AutoPress.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/prompts")]
public sealed class PromptsController(PromptService prompts) : ControllerBase
{
    [HttpGet]
    public async Task<Pagination<PromptDto>> List(CancellationToken cancellationToken)
    {
        var data = await prompts.ListAsync(cancellationToken);
        return this.Paginate(data);
    }

    [HttpGet("active")]
    public async Task<ActionResult<PromptDto>> Active(CancellationToken cancellationToken)
    {
        var prompt = await prompts.FindActiveAsync(cancellationToken);
        return prompt is null ? NotFound() : Ok(prompt);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<PromptDto>> Get(long id, CancellationToken cancellationToken)
    {
        var prompt = await prompts.FindAsync(id, cancellationToken);
        return prompt is null ? NotFound() : Ok(prompt);
    }

    [HttpPost]
    public async Task<ActionResult<PromptDto>> Create(
        [FromBody] UpsertPromptRequest request,
        CancellationToken cancellationToken)
    {
        var prompt = await prompts.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = prompt.Id }, prompt);
    }

    [HttpPut("{id:long}")]
    [HttpPatch("{id:long}")]
    public async Task<ActionResult<PromptDto>> Update(
        long id,
        [FromBody] UpsertPromptRequest request,
        CancellationToken cancellationToken)
    {
        var prompt = await prompts.UpdateAsync(id, request, cancellationToken);
        return prompt is null ? NotFound() : Ok(prompt);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var deleted = await prompts.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
