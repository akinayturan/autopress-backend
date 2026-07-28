using AutoPress.Api.Server.Utils;
using AutoPress.Models.PromptInputs;
using AutoPress.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/prompt-inputs")]
public sealed class PromptInputsController(PromptInputService promptInputs) : ControllerBase
{
    [HttpGet]
    public async Task<Pagination<PromptInputDto>> List(
        [FromQuery] string? status,
        [FromQuery] DateOnly? promptDate,
        [FromQuery] long? websiteId,
        CancellationToken cancellationToken)
    {
        var data = await promptInputs.ListAsync(status, promptDate, websiteId, cancellationToken);
        return this.Paginate(data);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<PromptInputDto>> Get(long id, [FromQuery] long? websiteId, CancellationToken cancellationToken)
    {
        var promptInput = await promptInputs.FindAsync(id, websiteId, cancellationToken);
        return promptInput is null ? NotFound() : Ok(promptInput);
    }

    [HttpGet("{id:long}/resolved-prompt")]
    public async Task<ActionResult<ResolvedPromptInputDto>> ResolvedPrompt(long id, CancellationToken cancellationToken)
    {
        var prompt = await promptInputs.ResolvePromptAsync(id, cancellationToken);
        return prompt is null ? NotFound() : Ok(prompt);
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

    [HttpPost("{id:long}/post")]
    public async Task<ActionResult<PromptInputDto>> LinkPost(
        long id,
        [FromBody] LinkPromptInputPostRequest request,
        CancellationToken cancellationToken)
    {
        var promptInput = await promptInputs.LinkPostAsync(id, request, cancellationToken);
        return promptInput is null ? NotFound() : Ok(promptInput);
    }
}
