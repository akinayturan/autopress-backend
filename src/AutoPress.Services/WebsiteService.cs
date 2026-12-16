using System.Text.RegularExpressions;
using AutoPress.Models.Websites;
using AutoPress.Query.Projections;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Services;

public sealed class WebsiteService(AppDbContext db)
{
    public Task<List<WebsiteDto>> ListAsync(CancellationToken cancellationToken = default)
        => db.Websites
            .AsNoTracking()
            .OrderByDescending(website => website.IsDefault)
            .ThenBy(website => website.Name)
            .ToWebsiteDtos()
            .ToListAsync(cancellationToken);

    public Task<WebsiteDto?> FindAsync(long id, CancellationToken cancellationToken = default)
        => db.Websites
            .AsNoTracking()
            .Where(website => website.Id == id)
            .ToWebsiteDtos()
            .SingleOrDefaultAsync(cancellationToken);

    public Task<WebsiteDto?> FindBySlugAsync(string slug, CancellationToken cancellationToken = default)
        => db.Websites
            .AsNoTracking()
            .Where(website => website.Slug == NormalizeSlug(slug))
            .ToWebsiteDtos()
            .SingleOrDefaultAsync(cancellationToken);

    public Task<WebsiteDto?> FindDefaultAsync(CancellationToken cancellationToken = default)
        => db.Websites
            .AsNoTracking()
            .Where(website => website.IsActive && website.IsDefault)
            .ToWebsiteDtos()
            .SingleOrDefaultAsync(cancellationToken);

    /// <summary>
    /// Resolves an active website strictly by its site key (slug).
    /// Returns null when the key is missing or inactive; never falls back to the default website.
    /// </summary>
    public Task<long?> ResolveActiveIdByKeyAsync(string siteKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(siteKey))
        {
            return Task.FromResult<long?>(null);
        }

        return db.Websites
            .AsNoTracking()
            .Where(website => website.IsActive && website.Slug == NormalizeSlug(siteKey))
            .Select(website => (long?)website.Id)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<long> ResolveIdAsync(long? websiteId, CancellationToken cancellationToken = default)
    {
        var query = db.Websites.AsNoTracking().Where(website => website.IsActive);
        var resolvedId = websiteId is null
            ? await query.Where(website => website.IsDefault).Select(website => (long?)website.Id).SingleOrDefaultAsync(cancellationToken)
            : await query.Where(website => website.Id == websiteId).Select(website => (long?)website.Id).SingleOrDefaultAsync(cancellationToken);

        return resolvedId ?? throw new ArgumentException(websiteId is null
            ? "A default active website is required."
            : "Website was not found or is inactive.");
    }

    /// <summary>
    /// Idempotently registers a website by site key: creates it when missing,
    /// otherwise updates the existing website. Re-running with the same inputs is a no-op.
    /// </summary>
    public async Task<WebsiteDto> EnsureAsync(UpsertWebsiteRequest request, CancellationToken cancellationToken = default)
    {
        var slug = NormalizeSlug(request.Slug);
        var existing = await db.Websites
            .AsNoTracking()
            .Where(website => website.Slug == slug)
            .Select(website => (long?)website.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (existing is null)
        {
            return await CreateAsync(request, cancellationToken);
        }

        return await UpdateAsync(existing.Value, request, cancellationToken)
            ?? throw new InvalidOperationException("Website could not be loaded after ensure.");
    }

    public async Task<WebsiteDto> CreateAsync(UpsertWebsiteRequest request, CancellationToken cancellationToken = default)
    {
        if (request.LogoMediaFileId is not null || request.DefaultSocialImageMediaFileId is not null)
        {
            throw new ArgumentException("Create the website before assigning site-owned media.");
        }

        if (request.IsDefault && !request.IsActive)
        {
            throw new ArgumentException("The default website must be active.");
        }

        var website = new WebsiteEntity
        {
            Name = NormalizeRequired(request.Name, "Name"),
            Slug = NormalizeSlug(request.Slug),
            Domain = NormalizeDomain(request.Domain),
            DefaultLanguageCode = NormalizeLanguageCode(request.DefaultLanguageCode),
            GoogleAnalyticsId = NormalizeOptional(request.GoogleAnalyticsId),
            GoogleSiteVerification = NormalizeOptional(request.GoogleSiteVerification),
            YandexVerification = NormalizeOptional(request.YandexVerification),
            LogoMediaFileId = request.LogoMediaFileId,
            DefaultSocialImageMediaFileId = request.DefaultSocialImageMediaFileId,
            IsActive = request.IsActive,
            IsDefault = request.IsDefault,
            CreatedAt = DateTimeOffset.UtcNow
        };

        await EnsureMediaBelongsToWebsiteAsync(website.LogoMediaFileId, null, "Logo", cancellationToken);
        await EnsureMediaBelongsToWebsiteAsync(website.DefaultSocialImageMediaFileId, null, "Default social image", cancellationToken);
        await SetDefaultAsync(website, cancellationToken);
        db.Websites.Add(website);
        await db.SaveChangesAsync(cancellationToken);

        return await FindAsync(website.Id, cancellationToken)
            ?? throw new InvalidOperationException("Website could not be loaded after create.");
    }

    public async Task<WebsiteDto?> UpdateAsync(long id, UpsertWebsiteRequest request, CancellationToken cancellationToken = default)
    {
        var website = await db.Websites.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (website is null)
        {
            return null;
        }

        website.Name = NormalizeRequired(request.Name, "Name");
        website.Slug = NormalizeSlug(request.Slug);
        website.Domain = NormalizeDomain(request.Domain);
        website.DefaultLanguageCode = NormalizeLanguageCode(request.DefaultLanguageCode);
        website.GoogleAnalyticsId = NormalizeOptional(request.GoogleAnalyticsId);
        website.GoogleSiteVerification = NormalizeOptional(request.GoogleSiteVerification);
        website.YandexVerification = NormalizeOptional(request.YandexVerification);
        website.LogoMediaFileId = request.LogoMediaFileId;
        website.DefaultSocialImageMediaFileId = request.DefaultSocialImageMediaFileId;
        website.IsActive = request.IsActive;
        website.IsDefault = request.IsDefault;
        website.UpdatedAt = DateTimeOffset.UtcNow;

        if (website.IsDefault && !website.IsActive)
        {
            throw new ArgumentException("The default website must be active.");
        }

        await EnsureMediaBelongsToWebsiteAsync(website.LogoMediaFileId, website.Id, "Logo", cancellationToken);
        await EnsureMediaBelongsToWebsiteAsync(website.DefaultSocialImageMediaFileId, website.Id, "Default social image", cancellationToken);
        await SetDefaultAsync(website, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return await FindAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        var website = await db.Websites.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (website is null)
        {
            return false;
        }

        if (website.IsDefault)
        {
            throw new InvalidOperationException("The default website cannot be deleted.");
        }

        var hasContent = await db.Posts.AnyAsync(post => post.WebsiteId == id, cancellationToken)
            || await db.Pages.AnyAsync(page => page.WebsiteId == id, cancellationToken)
            || await db.MediaFiles.AnyAsync(media => media.WebsiteId == id, cancellationToken);
        if (hasContent)
        {
            throw new InvalidOperationException("A website with content cannot be deleted.");
        }

        db.Websites.Remove(website);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task SetDefaultAsync(WebsiteEntity website, CancellationToken cancellationToken)
    {
        var hasDefault = await db.Websites.AnyAsync(item => item.IsDefault && item.Id != website.Id, cancellationToken);
        if (!website.IsDefault && !hasDefault)
        {
            website.IsDefault = true;
        }

        if (website.IsDefault)
        {
            // Tracked update (instead of ExecuteUpdateAsync) so the same code path
            // works on every provider, including the in-memory test provider.
            var otherDefaults = await db.Websites
                .Where(item => item.IsDefault && item.Id != website.Id)
                .ToListAsync(cancellationToken);
            foreach (var other in otherDefaults)
            {
                other.IsDefault = false;
            }
        }
    }

    private async Task EnsureMediaBelongsToWebsiteAsync(long? mediaFileId, long? websiteId, string field, CancellationToken cancellationToken)
    {
        if (mediaFileId is null || websiteId is null)
        {
            return;
        }

        var belongsToWebsite = await db.MediaFiles
            .AnyAsync(media => media.Id == mediaFileId && media.WebsiteId == websiteId, cancellationToken);
        if (!belongsToWebsite)
        {
            throw new ArgumentException($"{field} media must belong to the website.");
        }
    }

    private static string NormalizeRequired(string value, string field)
    {
        var normalized = value.Trim();
        return string.IsNullOrWhiteSpace(normalized)
            ? throw new ArgumentException($"{field} is required.")
            : normalized;
    }

    private static string NormalizeSlug(string value)
    {
        var normalized = NormalizeRequired(value, "Slug").ToLowerInvariant();
        normalized = Regex.Replace(normalized, @"[^a-z0-9]+", "-").Trim('-');
        return string.IsNullOrWhiteSpace(normalized)
            ? throw new ArgumentException("Slug is required.")
            : normalized;
    }

    private static string NormalizeDomain(string value)
    {
        var normalized = NormalizeRequired(value, "Domain")
            .Replace("https://", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("http://", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim('/')
            .ToLowerInvariant();

        return normalized.Contains('/') || normalized.Contains(' ')
            ? throw new ArgumentException("Domain must be a host name without a path.")
            : normalized;
    }

    private static string NormalizeLanguageCode(string value)
        => NormalizeRequired(value, "DefaultLanguageCode").ToLowerInvariant();

    private static string? NormalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }
}
