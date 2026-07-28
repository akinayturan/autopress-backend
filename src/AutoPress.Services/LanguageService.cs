using AutoPress.Models.Languages;
using AutoPress.Query.Projections;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Services;

public sealed class LanguageService(AppDbContext db)
{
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
        => db.LanguageKeys
            .AsNoTracking()
            .OrderBy(languageKey => languageKey.Key)
            .Select(languageKey => new LanguageKeyDto
            {
                Key = languageKey.Key,
                Description = languageKey.Description
            })
            .ToListAsync(cancellationToken);

    public async Task<LanguageMessagesResult?> GetMessagesAsync(long id, CancellationToken cancellationToken = default)
    {
        var keys = await db.LanguageKeys
            .AsNoTracking()
            .Select(languageKey => languageKey.Key)
            .ToListAsync(cancellationToken);
        var messages = new Dictionary<string, string>(StringComparer.Ordinal);
        var lastModified = DateTimeOffset.MinValue;
        long? languageId = id;

        while (languageId is not null)
        {
            var language = await db.Languages
                .AsNoTracking()
                .Include(item => item.Values)
                .SingleOrDefaultAsync(item => item.Id == languageId, cancellationToken);
            if (language is null)
            {
                return null;
            }

            lastModified = Max(lastModified, language.UpdatedAt ?? language.CreatedAt);
            foreach (var value in language.Values)
            {
                messages.TryAdd(value.Key, value.Value);
            }

            if (messages.Count == keys.Count)
            {
                break;
            }

            languageId = language.ParentId;
        }

        foreach (var key in keys)
        {
            messages.TryAdd(key, string.Empty);
        }

        return new LanguageMessagesResult(messages, lastModified);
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
        await EnsureValueKeysExistAsync(request.Values, cancellationToken);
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

    private async Task EnsureValueKeysExistAsync(
        Dictionary<string, string?>? values,
        CancellationToken cancellationToken)
    {
        var requestedKeys = values?.Keys.Distinct(StringComparer.Ordinal).ToList() ?? [];
        if (requestedKeys.Count == 0)
        {
            return;
        }

        var existingKeys = await db.LanguageKeys
            .Where(languageKey => requestedKeys.Contains(languageKey.Key))
            .Select(languageKey => languageKey.Key)
            .ToListAsync(cancellationToken);
        var unknownKeys = requestedKeys.Except(existingKeys, StringComparer.Ordinal).ToList();
        if (unknownKeys.Count > 0)
        {
            throw new ArgumentException($"Unknown language keys: {string.Join(", ", unknownKeys)}.");
        }
    }

    private static DateTimeOffset Max(DateTimeOffset left, DateTimeOffset right)
        => left > right ? left : right;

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

public sealed record LanguageMessagesResult(
    IReadOnlyDictionary<string, string> Messages,
    DateTimeOffset LastModified);
