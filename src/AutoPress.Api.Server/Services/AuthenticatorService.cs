using System.Security.Claims;
using AutoPress.Models.Users;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using JustAuthenticator.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Api.Server.Services;

public sealed class AuthClient
{
    public required string Id { get; init; }
    public required string Password { get; init; }
}

public sealed class AuthenticatorService(AppDbContext db) : IAuthenticatorService<AuthClient, UserEntity>
{
    private static readonly List<AuthClient> Clients =
    [
        new()
        {
            Id = "autopress-portal",
            Password = "$2a$12$7rOrAQYVZA7/SHNLLVwoM.MW6QCG5.tAasOYtc7zNsc9IREn7csBy"
        }
    ];

    public Task<AuthClient?> GetClient(string clientId, IPassword clientSecret)
    {
        var client = Clients.SingleOrDefault(item => item.Id == clientId);
        if (client is null || !clientSecret.Compare(client.Password))
        {
            return Task.FromResult<AuthClient?>(null);
        }

        return Task.FromResult<AuthClient?>(client);
    }

    public async Task<UserEntity?> GetUser(AuthClient client, string username, IPassword password, bool trusted)
    {
        var normalized = username.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(item => item.Email.ToLower() == normalized);
        if (user is null || !password.Compare(user.Password))
        {
            return null;
        }

        return user;
    }

    public Task<ClaimsIdentity> MakeClaims(AuthClient client, UserEntity user)
    {
        var claims = new ClaimsIdentity();
        claims.AddClaim(new Claim("user_id", user.Id.ToString()));
        claims.AddClaim(new Claim("type", ((int)user.Type).ToString()));
        claims.AddClaim(new Claim(ClaimTypes.Role, user.Type switch
        {
            UserType.Admin => "Admin",
            _ => throw new ArgumentOutOfRangeException(nameof(user.Type))
        }));

        return Task.FromResult(claims);
    }

    public async Task SaveToken(AuthClient client, UserEntity user, ICode token, bool disposable)
    {
        db.Tokens.Add(new TokenEntity
        {
            ClientId = client.Id,
            Id = token.id,
            CreatedAt = DateTimeOffset.UtcNow,
            ShouldDispose = disposable,
            Password = token.password.Hashed,
            UserId = user.Id
        });

        await db.SaveChangesAsync();
    }

    public async Task<UserEntity?> ValidateToken(AuthClient client, ICode token, bool dispose)
    {
        var storedToken = await db.Tokens
            .Include(item => item.User)
            .FirstOrDefaultAsync(item =>
                item.ClientId == client.Id &&
                item.Id == token.id &&
                item.ShouldDispose == dispose);

        if (storedToken is null || !token.password.Compare(storedToken.Password))
        {
            return null;
        }

        if (dispose)
        {
            db.Tokens.Remove(storedToken);
            await db.SaveChangesAsync();
        }

        return storedToken.User;
    }
}
