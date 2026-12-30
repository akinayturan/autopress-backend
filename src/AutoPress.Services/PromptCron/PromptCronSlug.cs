using AutoPress.Storage;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Services.PromptCron;

internal static class PromptCronSlug
{
    internal const int MaxLength = 80;

    // Resolve saved metadata again inside the publication transaction, including on retries.
    internal static async Task<string> ResolveAsync(AppDbContext db, long websiteId,
        string requested, string body, CancellationToken token)
    {
        var candidate = requested;
        for (var number = 2; ; number++)
        {
            var existing = await db.Posts.AsNoTracking()
                .Where(post => post.WebsiteId == websiteId && post.Slug == candidate)
                .Select(post => new { post.ContentEn })
                .SingleOrDefaultAsync(token);
            if (existing is null && !await db.Pages.AnyAsync(
                page => page.WebsiteId == websiteId && page.Slug == candidate, token))
                return candidate;

            if (existing?.ContentEn is { } previous &&
                (body == previous || PromptCronArticle.IsTooSimilar(body, previous)))
                throw new PromptCronProviderException("The generated article duplicates an existing post.", false);

            var suffix = FormattableString.Invariant($"-{number}");
            candidate = requested[..Math.Min(requested.Length, MaxLength - suffix.Length)].TrimEnd('-') + suffix;
        }
    }
}
