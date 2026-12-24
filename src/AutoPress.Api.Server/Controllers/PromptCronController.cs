using AutoPress.Services.PromptCron;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/prompt-cron")]
public sealed class PromptCronController(PromptCronQueue queue) : ControllerBase
{
    [HttpGet]
    public Task<PromptCronOverview> Overview(CancellationToken token, [FromQuery] bool includeFuture = false)
        => queue.GetOverviewAsync(token, includeFuture);

    [HttpGet("runs/{id:guid}")]
    public async Task<ActionResult<PromptCronRunView>> Get(Guid id, CancellationToken token)
        => await queue.GetAsync(id, token) is { } run ? Ok(run) : NotFound();

    [HttpPost("runs")]
    public async Task<ActionResult<PromptCronRunView>> Start(StartPromptCronRun request, CancellationToken token)
    {
        try
        {
            var run = await queue.StartAsync(request.PromptInputId, token, request.IncludeFuture);
            return AcceptedAtAction(nameof(Get), new { id = run.Id }, run);
        }
        catch (PromptCronConflict conflict)
        {
            return Conflict(new ProblemDetails { Title = conflict.Message, Status = 409 });
        }
    }

    [HttpPost("runs/{id:guid}/retry")]
    public async Task<ActionResult<PromptCronRunView>> Retry(Guid id, CancellationToken token)
    {
        try
        {
            var run = await queue.RetryAsync(id, token);
            return run is null ? NotFound() : AcceptedAtAction(nameof(Get), new { id }, run);
        }
        catch (PromptCronConflict conflict)
        {
            return Conflict(new ProblemDetails { Title = conflict.Message, Status = 409 });
        }
    }
}

public sealed record StartPromptCronRun(long PromptInputId, bool IncludeFuture = false);
