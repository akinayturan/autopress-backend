using AutoPress.Api.Server.Utils;
using AutoPress.Models.Users;
using AutoPress.Query.Projections;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using JustAuthenticator.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Api.Server.Controllers;

[Authorize]
[ApiController]
[Route("api/user")]
public sealed class UserController(AppDbContext db, IPasswordProvider passwordProvider) : ControllerBase
{
    [HttpGet]
    public async Task<Pagination<UserDto>> List(string? query = null, CancellationToken cancellationToken = default)
    {
        var data = await db.Users
            .Where(user => query == null ||
                           EF.Functions.ILike((user.FirstName ?? "") + " " + (user.LastName ?? ""), $"%{query}%") ||
                           EF.Functions.ILike(user.Email, $"%{query}%"))
            .OrderBy(user => user.Id)
            .ToUserDtos()
            .ToListAsync(cancellationToken);

        return this.Paginate(data);
    }

    [HttpGet("me")]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserDto>> Get(int? id, CancellationToken cancellationToken)
    {
        id ??= int.Parse(User.FindFirst("user_id")?.Value ?? "0");

        var user = await db.Users
            .Where(item => item.Id == id)
            .ToUserDtos()
            .SingleOrDefaultAsync(cancellationToken);

        return user is null ? NotFound() : Ok(user);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await db.Users
            .Where(user => user.Id == id)
            .ExecuteDeleteAsync(cancellationToken);

        return deleted == 0 ? NotFound() : Ok();
    }

    [HttpPatch("me")]
    public Task<ActionResult<UserDto>> UpdateMe([FromBody] UserDto request, CancellationToken cancellationToken)
    {
        var id = int.Parse(User.FindFirst("user_id")?.Value ?? "0");
        return Update(id, request, cancellationToken);
    }

    [HttpPut]
    [HttpPatch("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<UserDto>> Update(int? id, [FromBody] UserDto request, CancellationToken cancellationToken)
    {
        UserEntity user;

        if (id is null)
        {
            user = new UserEntity
            {
                CreatedAt = DateTimeOffset.UtcNow,
                Email = NormalizeEmail(request.Email),
                Password = "",
                Type = request.Type ?? UserType.Admin
            };
            db.Users.Add(user);
        }
        else
        {
            user = await db.Users.SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
                ?? throw new ArgumentException("User not found.");
            user.UpdatedAt = DateTimeOffset.UtcNow;
        }

        user.FirstName = request.FirstName?.Trim();
        user.LastName = request.LastName?.Trim();
        user.Email = NormalizeEmail(request.Email);
        user.Type = request.Type ?? user.Type;

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            user.Password = passwordProvider.Generate(request.Password).Hashed;
            user.PasswordSetAt = DateTimeOffset.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);

        return await Get(user.Id, cancellationToken);
    }

    private static string NormalizeEmail(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("Email is required.");
        }

        return normalized;
    }
}
