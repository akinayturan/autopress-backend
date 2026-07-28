using AutoPress.Models.Prompts;
using AutoPress.Query.Projections;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Services;

public sealed class PromptService(AppDbContext db, WebsiteService websites)
{
    public async Task<List<PromptDto>> ListAsync(long? websiteId = null, CancellationToken cancellationToken = default)
    {
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        return await db.Prompts
            .AsNoTracking()
            .Where(prompt => prompt.WebsiteId == resolvedWebsiteId)
            .OrderByDescending(prompt => prompt.IsActive)
            .ThenBy(prompt => prompt.Name)
            .ToPromptDtos()
            .ToListAsync(cancellationToken);
    }

    public async Task<PromptDto?> FindAsync(long id, long? websiteId = null, CancellationToken cancellationToken = default)
    {
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        return await db.Prompts
            .AsNoTracking()
            .Where(prompt => prompt.Id == id && prompt.WebsiteId == resolvedWebsiteId)
            .ToPromptDtos()
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<PromptDto?> FindActiveAsync(long? websiteId = null, CancellationToken cancellationToken = default)
    {
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        return await db.Prompts
            .AsNoTracking()
            .Where(prompt => prompt.WebsiteId == resolvedWebsiteId && prompt.IsActive)
            .OrderBy(prompt => prompt.Id)
            .ToPromptDtos()
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PromptDto> CreateAsync(UpsertPromptRequest request, CancellationToken cancellationToken = default)
    {
        var prompt = new PromptEntity
        {
            WebsiteId = await websites.ResolveIdAsync(request.WebsiteId, cancellationToken),
            Name = NormalizeRequired(request.Name, "Name"),
            Key = NormalizeKey(request.Key),
            Description = NormalizeOptional(request.Description),
            Content = NormalizeRequired(request.Content, "Content"),
            IsActive = request.IsActive,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.Prompts.Add(prompt);
        await DeactivateOthersIfNeededAsync(prompt, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return await FindAsync(prompt.Id, prompt.WebsiteId, cancellationToken)
            ?? throw new InvalidOperationException("Prompt could not be loaded after create.");
    }

    public async Task<PromptDto?> UpdateAsync(long id, UpsertPromptRequest request, CancellationToken cancellationToken = default)
    {
        var prompt = await db.Prompts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (prompt is null)
        {
            return null;
        }

        prompt.Name = NormalizeRequired(request.Name, "Name");
        prompt.Key = NormalizeKey(request.Key);
        prompt.Description = NormalizeOptional(request.Description);
        prompt.Content = NormalizeRequired(request.Content, "Content");
        prompt.IsActive = request.IsActive;
        prompt.UpdatedAt = DateTimeOffset.UtcNow;

        await DeactivateOthersIfNeededAsync(prompt, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return await FindAsync(prompt.Id, prompt.WebsiteId, cancellationToken);
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default)
        => await db.Prompts
            .Where(prompt => prompt.Id == id)
            .ExecuteDeleteAsync(cancellationToken) > 0;

    private async Task DeactivateOthersIfNeededAsync(PromptEntity prompt, CancellationToken cancellationToken)
    {
        if (!prompt.IsActive)
        {
            return;
        }

        await db.Prompts
            .Where(existing => existing.Id != prompt.Id && existing.WebsiteId == prompt.WebsiteId && existing.IsActive)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(existing => existing.IsActive, false)
                .SetProperty(existing => existing.UpdatedAt, DateTimeOffset.UtcNow),
                cancellationToken);
    }

    private static string NormalizeRequired(string value, string field)
    {
        var normalized = value.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException($"{field} is required.");
        }

        return normalized;
    }

    private static string NormalizeKey(string value)
    {
        var normalized = NormalizeRequired(value, "Key").Trim().ToLowerInvariant();
        return normalized.Replace(' ', '-');
    }

    private static string? NormalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }
}
