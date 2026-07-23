using AutoPress.Api.Server.Utils;
using AutoPress.Models.PromptInputs;
using AutoPress.Services;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Route("api/prompt-inputs")]
public sealed class PromptInputsController(PromptInputService promptInputs) : ControllerBase
{
    [HttpGet]
    public async Task<Pagination<PromptInputDto>> List(
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var data = await promptInputs.ListAsync(status, cancellationToken);
        return this.Paginate(data);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<PromptInputDto>> Get(long id, CancellationToken cancellationToken)
    {
        var promptInput = await promptInputs.FindAsync(id, cancellationToken);
        return promptInput is null ? NotFound() : Ok(promptInput);
    }

    [HttpPut("{id:long}")]
    [HttpPatch("{id:long}")]
    public async Task<ActionResult<PromptInputDto>> Update(
        long id,
        [FromBody] UpsertPromptInputRequest request,
        CancellationToken cancellationToken)
    {
        var promptInput = await promptInputs.UpdateAsync(id, request, cancellationToken);
        return promptInput is null ? NotFound() : Ok(promptInput);
    }
}
