using AutoPress.Api.Server.Utils;
using AutoPress.Models.Languages;
using AutoPress.Services;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Route("api/language")]
public sealed class LanguageController(LanguageService languages) : ControllerBase
{
    [HttpGet]
    public async Task<Pagination<LanguageDto>> List(CancellationToken cancellationToken = default)
    {
        var data = await languages.ListAsync(cancellationToken);
        return this.Paginate(data);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<LanguageDto>> Get(long id, CancellationToken cancellationToken)
    {
        var language = await languages.FindAsync(id, cancellationToken);
        return language is null ? NotFound() : Ok(language);
    }

    [HttpGet("keys")]
    public Task<List<LanguageKeyDto>> Keys(CancellationToken cancellationToken)
        => languages.ListKeysAsync(cancellationToken);
}
