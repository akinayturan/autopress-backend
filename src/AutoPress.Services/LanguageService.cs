using AutoPress.Models.Languages;

namespace AutoPress.Services;

public sealed class LanguageService
{
    private static readonly LanguageDto[] Languages =
    [
        new()
        {
            Id = 1,
            Name = "English",
            LanguageName = "English",
            LanguageCode = "en",
            Priority = 1,
            CreatedAt = DateTimeOffset.UnixEpoch
        },
        new()
        {
            Id = 2,
            Name = "Türkçe",
            LanguageName = "Turkish",
            LanguageCode = "tr",
            Priority = 2,
            CreatedAt = DateTimeOffset.UnixEpoch
        },
        new()
        {
            Id = 3,
            Name = "Português",
            LanguageName = "Portuguese",
            LanguageCode = "pt",
            Priority = 3,
            CreatedAt = DateTimeOffset.UnixEpoch
        }
    ];

    private static readonly List<LanguageKeyDto> Keys =
    [
        new() { Key = "NAME", Description = "Display label for name fields." },
        new() { Key = "TITLE", Description = "Display label for title fields." },
        new() { Key = "CONTENT", Description = "Display label for content fields." },
        new() { Key = "STATUS", Description = "Display label for status fields." },
        new() { Key = "PROMPT_CONTENT", Description = "Display label for prompt template content." }
    ];

    public Task<List<LanguageDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Languages.OrderBy(language => language.Priority).ToList());
    }

    public Task<LanguageDto?> FindAsync(long id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Languages.SingleOrDefault(language => language.Id == id));
    }

    public Task<List<LanguageKeyDto>> ListKeysAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Keys);
    }
}
