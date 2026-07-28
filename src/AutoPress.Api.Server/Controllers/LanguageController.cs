using AutoPress.Api.Server.Utils;
using AutoPress.Models.Languages;
using AutoPress.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/language")]
public sealed class LanguageController(LanguageService languages, IOutputCacheStore outputCache) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<Pagination<LanguageDto>> List(CancellationToken cancellationToken = default)
    {
        var data = await languages.ListAsync(cancellationToken);
        return this.Paginate(data);
    }

    [HttpGet("{id:long}")]
    [AllowAnonymous]
    public async Task<ActionResult<LanguageDto>> Get(long id, CancellationToken cancellationToken)
    {
        var language = await languages.FindAsync(id, cancellationToken);
        return language is null ? NotFound() : Ok(language);
    }

    [HttpGet("keys")]
    [AllowAnonymous]
    public Task<List<LanguageKeyDto>> Keys(CancellationToken cancellationToken)
        => languages.ListKeysAsync(cancellationToken);

    [HttpGet("{id:long}/messages.json")]
    [AllowAnonymous]
    [OutputCache(PolicyName = "Languages")]
    public async Task<ActionResult<IReadOnlyDictionary<string, string>>> Messages(long id, CancellationToken cancellationToken)
    {
        var result = await languages.GetMessagesAsync(id, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        Response.Headers.LastModified = result.LastModified.ToString("R");
        return Ok(result.Messages);
    }

    [HttpPut]
    public async Task<ActionResult<LanguageDto>> Create(
        [FromBody] LanguageDto request,
        CancellationToken cancellationToken)
    {
        var language = await languages.SaveAsync(null, request, cancellationToken);
        await outputCache.EvictByTagAsync("languages", cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = language.Id }, language);
    }

    [HttpPut("{id:long}")]
    [HttpPatch("{id:long}")]
    public async Task<ActionResult<LanguageDto>> Update(
        long id,
        [FromBody] LanguageDto request,
        CancellationToken cancellationToken)
    {
        var language = await languages.SaveAsync(id, request, cancellationToken);
        await outputCache.EvictByTagAsync("languages", cancellationToken);
        return Ok(language);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var deleted = await languages.DeleteAsync(id, cancellationToken);
        if (deleted)
        {
            await outputCache.EvictByTagAsync("languages", cancellationToken);
        }
        return deleted ? NoContent() : NotFound();
    }
}
