using AutoPress.Models.Media;
using AutoPress.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/media")]
public sealed class MediaController(MediaService media) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<ActionResult<MediaFileDto>> Upload(
        IFormFile file,
        [FromForm] string? altText,
        [FromForm] DateTimeOffset? folderDate,
        [FromForm] long? websiteId,
        CancellationToken cancellationToken)
    {
        if (file.Length == 0)
        {
            return BadRequest("File is empty.");
        }

        await using var stream = file.OpenReadStream();
        var result = await media.UploadAsync(
            stream,
            file.FileName,
            file.ContentType,
            altText,
            folderDate,
            websiteId,
            cancellationToken);

        return Created(result.PublicUrl, result);
    }
}
