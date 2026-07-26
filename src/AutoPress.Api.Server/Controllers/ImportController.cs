using AutoPress.Models.Imports;
using AutoPress.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/import")]
public sealed class ImportController(WordPressImportService importer) : ControllerBase
{
    [HttpPost("wordpress")]
    public Task<WordPressImportResult> WordPress(
        [FromBody] WordPressImportRequest request,
        CancellationToken cancellationToken)
        => importer.ImportAsync(
            new Uri(request.BaseUrl),
            request.PerPage ?? 50,
            request.MaxPages,
            cancellationToken);
}

public sealed record WordPressImportRequest
{
    public string BaseUrl { get; init; } = "https://eskipano.com";
    public int? PerPage { get; init; }
    public int? MaxPages { get; init; }
}
