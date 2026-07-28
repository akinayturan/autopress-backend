using AutoPress.Models.Languages;
using AutoPress.Query.Projections;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Services;

public sealed class LanguageService(AppDbContext db)
{
    private static readonly List<LanguageKeyDto> Keys =
    [
        new() { Key = "NAME", Description = "Display label for name fields." },
        new() { Key = "TITLE", Description = "Display label for title fields." },
        new() { Key = "CONTENT", Description = "Display label for content fields." },
        new() { Key = "STATUS", Description = "Display label for status fields." },
        new() { Key = "PROMPT_CONTENT", Description = "Display label for prompt template content." },
        new() { Key = "PAGINATION", Description = "Accessible label for pagination navigation." },
        new() { Key = "POSTS", Description = "Label for post collections and pagination totals." },
        new() { Key = "FIRST", Description = "Label for the first pagination page." },
        new() { Key = "PREVIOUS", Description = "Label for the previous pagination page." },
        new() { Key = "NEXT", Description = "Label for the next pagination page." },
        new() { Key = "LAST", Description = "Label for the last pagination page." },
        new() { Key = "CATEGORIES", Description = "Label for category collections." },
        new() { Key = "TAGS", Description = "Label for tag collections." },
        new() { Key = "ARCHIVES", Description = "Label for archive collections." },
        new() { Key = "SEARCH", Description = "Label for post search." },
        new() { Key = "ALL_POSTS", Description = "Label for the complete post collection." },
        new() { Key = "NO_POSTS", Description = "Empty-state label for post collections." }
    ];

    public async Task<List<LanguageDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await db.Languages
            .AsNoTracking()
            .OrderBy(language => language.Priority)
            .ThenBy(language => language.Name)
            .ToLanguageDtos()
            .ToListAsync(cancellationToken);
    }

    public async Task<LanguageDto?> FindAsync(long id, CancellationToken cancellationToken = default)
    {
        var language = await db.Languages
            .AsNoTracking()
            .Where(item => item.Id == id)
            .ToLanguageDtos()
            .SingleOrDefaultAsync(cancellationToken);

        if (language is null)
        {
            return null;
        }

        var values = await db.LanguageValues
            .AsNoTracking()
            .Where(value => value.LanguageId == id)
            .ToDictionaryAsync(value => value.Key, value => (string?)value.Value, cancellationToken);

        return language with { Values = values };
    }

    public Task<List<LanguageKeyDto>> ListKeysAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Keys);
    }

    public async Task<LanguageDto> SaveAsync(long? id, LanguageDto request, CancellationToken cancellationToken = default)
    {
        LanguageEntity language;
        if (id is null)
        {
            language = new LanguageEntity
            {
                Name = NormalizeRequired(request.Name, "Name"),
                LanguageName = NormalizeRequired(request.LanguageName, "Language"),
                LanguageCode = NormalizeLanguageCode(request.LanguageCode),
                CreatedAt = DateTimeOffset.UtcNow
            };
            db.Languages.Add(language);
        }
        else
        {
            language = await db.Languages
                .Include(item => item.Values)
                .SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
                ?? throw new ArgumentException("Language not found.");

            language.UpdatedAt = DateTimeOffset.UtcNow;
        }

        language.Enabled = request.Enabled;
        language.Priority = request.Priority;
        language.Name = NormalizeRequired(request.Name, "Name");
        language.LanguageName = NormalizeRequired(request.LanguageName, "Language");
        language.LanguageCode = NormalizeLanguageCode(request.LanguageCode);
        language.IconId = request.Icon?.Id > 0 ? request.Icon.Id : null;
        language.ParentId = request.Parent?.Id > 0 ? request.Parent.Id : null;

        await EnsureParentIsValidAsync(language.ParentId, id, cancellationToken);
        SyncValues(language, request.Values ?? []);

        await db.SaveChangesAsync(cancellationToken);

        return await FindAsync(language.Id, cancellationToken)
            ?? throw new InvalidOperationException("Language could not be loaded after save.");
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        await db.Languages
            .Where(language => language.ParentId == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(language => language.ParentId, (long?)null), cancellationToken);

        return await db.Languages
            .Where(language => language.Id == id)
            .ExecuteDeleteAsync(cancellationToken) > 0;
    }

    private async Task EnsureParentIsValidAsync(long? parentId, long? languageId, CancellationToken cancellationToken)
    {
        if (parentId is null)
        {
            return;
        }

        if (parentId == languageId)
        {
            throw new ArgumentException("A language cannot be its own parent.");
        }

        var exists = await db.Languages.AnyAsync(language => language.Id == parentId, cancellationToken);
        if (!exists)
        {
            throw new ArgumentException("Parent language was not found.");
        }
    }

    private static void SyncValues(LanguageEntity language, Dictionary<string, string?> values)
    {
        var filtered = values
            .Where(item => !string.IsNullOrWhiteSpace(item.Value))
            .ToDictionary(item => item.Key, item => item.Value!.Trim());

        language.Values.RemoveAll(value => !filtered.ContainsKey(value.Key));

        foreach (var (key, value) in filtered)
        {
            var existing = language.Values.FirstOrDefault(item => item.Key == key);
            if (existing is null)
            {
                language.Values.Add(new LanguageValueEntity
                {
                    Key = key,
                    Value = value,
                    CreatedAt = DateTimeOffset.UtcNow
                });
                continue;
            }

            if (existing.Value != value)
            {
                existing.Value = value;
                existing.UpdatedAt = DateTimeOffset.UtcNow;
            }
        }
    }

    private static string NormalizeRequired(string? value, string field)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException($"{field} is required.");
        }

        return normalized;
    }

    private static string NormalizeLanguageCode(string? value)
        => NormalizeRequired(value, "Language code").ToLowerInvariant();
}
