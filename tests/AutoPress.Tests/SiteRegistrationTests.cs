using AutoPress.Models.Websites;
using AutoPress.Services;

namespace AutoPress.Tests;

/// <summary>
/// Bilgiotu site registration must be repeatable and must preserve the existing
/// default (Eski Pano) website.
/// </summary>
public sealed class SiteRegistrationTests
{
    private static UpsertWebsiteRequest BilgiotuRequest(string name = "Bilgiotu") => new()
    {
        Name = name,
        Slug = TestData.BilgiotuKey,
        Domain = "bilgiotu.com",
        DefaultLanguageCode = "tr",
        IsActive = true
    };

    [Fact]
    public async Task EnsureSite_RegistersBilgiotu_WithTurkishPrimaryLanguage()
    {
        using var db = TestData.CreateDb();
        var websites = new WebsiteService(db);
        TestData.AddWebsite(db, TestData.EskiPanoKey, isDefault: true);

        var site = await websites.EnsureAsync(BilgiotuRequest());

        Assert.Equal(TestData.BilgiotuKey, site.Slug);
        Assert.Equal("bilgiotu.com", site.Domain);
        Assert.Equal("tr", site.DefaultLanguageCode);
        Assert.True(site.IsActive);
        Assert.False(site.IsDefault);
    }

    [Fact]
    public async Task EnsureSite_IsIdempotent_RerunUpdatesInsteadOfDuplicating()
    {
        using var db = TestData.CreateDb();
        var websites = new WebsiteService(db);
        TestData.AddWebsite(db, TestData.EskiPanoKey, isDefault: true);

        var first = await websites.EnsureAsync(BilgiotuRequest());
        var second = await websites.EnsureAsync(BilgiotuRequest());
        Assert.Equal(first.Id, second.Id);
        Assert.Equal(2, db.Websites.Count());

        var renamed = await websites.EnsureAsync(BilgiotuRequest("Bilgiotu.com"));
        Assert.Equal(first.Id, renamed.Id);
        Assert.Equal("Bilgiotu.com", renamed.Name);
        Assert.Equal(2, db.Websites.Count());
    }

    [Fact]
    public async Task RegisteringBilgiotu_LeavesEskiPanoAsDefaultSite()
    {
        using var db = TestData.CreateDb();
        var websites = new WebsiteService(db);
        var eskiPano = await websites.EnsureAsync(new UpsertWebsiteRequest
        {
            Name = "Eski Pano",
            Slug = TestData.EskiPanoKey,
            Domain = "eskipano.com",
            DefaultLanguageCode = "tr",
            IsActive = true,
            IsDefault = true
        });

        await websites.EnsureAsync(BilgiotuRequest());

        var defaultSite = await websites.FindDefaultAsync();
        Assert.Equal(eskiPano.Id, defaultSite?.Id);

        // The legacy default-site resolution keeps serving Eski Pano.
        Assert.Equal(eskiPano.Id, await websites.ResolveIdAsync(null));
    }

    [Fact]
    public async Task ResolveActiveIdByKey_StrictSemantics_NeverFallsBack()
    {
        using var db = TestData.CreateDb();
        var websites = new WebsiteService(db);
        var eskiPano = TestData.AddWebsite(db, TestData.EskiPanoKey, isDefault: true);
        var bilgiotu = TestData.AddWebsite(db, TestData.BilgiotuKey);
        TestData.AddWebsite(db, "duraklatilmis", isActive: false);

        Assert.Equal(bilgiotu.Id, await websites.ResolveActiveIdByKeyAsync("bilgiotu"));
        Assert.Equal(bilgiotu.Id, await websites.ResolveActiveIdByKeyAsync("Bilgiotu"));
        Assert.Equal(eskiPano.Id, await websites.ResolveActiveIdByKeyAsync("eskipano"));
        Assert.Null(await websites.ResolveActiveIdByKeyAsync("duraklatilmis"));
        Assert.Null(await websites.ResolveActiveIdByKeyAsync("yok-boyle-bir-site"));
        Assert.Null(await websites.ResolveActiveIdByKeyAsync(string.Empty));
        Assert.Null(await websites.ResolveActiveIdByKeyAsync("   "));
    }
}
