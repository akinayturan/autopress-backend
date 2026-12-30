using AutoPress.Models.Posts;
using AutoPress.Services.PromptCron;
using Xunit;

namespace AutoPress.Tests;

public class PromptCronSlugTests
{
    [Fact]
    public async Task RetryUsesFirstFreeSiteSlugWithoutChangingExistingPosts()
    {
        using var db = TestData.CreateDb();
        var site = TestData.AddWebsite(db, "eskipano", isDefault: true);
        var other = TestData.AddWebsite(db, "bilgiotu");
        const string slug = "ritual-of-the-slide-projector";
        TestData.AddPost(db, other.Id, slug);
        Task<string> Resolve() => PromptCronSlug.ResolveAsync(db, site.Id, slug, "New article", default);
        Assert.Equal(slug, await Resolve());
        var original = TestData.AddPost(db, site.Id, slug);
        Assert.Equal(slug + "-2", await Resolve());
        TestData.AddPost(db, site.Id, slug + "-2", PostStatus.Scheduled);
        TestData.AddPage(db, site.Id, slug + "-3");
        TestData.AddPost(db, site.Id, slug + "-4", PostStatus.Draft);
        Assert.Equal(slug + "-5", await Resolve());
        Assert.Equal(slug + "-5", await Resolve());
        Assert.Equal(slug, original.Slug);
        Assert.False(db.ChangeTracker.HasChanges());
    }

    [Fact]
    public async Task TruncatesBeforeSuffixAndRemovesTrailingSeparator()
    {
        using var db = TestData.CreateDb();
        var site = TestData.AddWebsite(db, "eskipano", isDefault: true);
        var stem = new string('a', 77);
        var slug = stem + "-ab";
        TestData.AddPost(db, site.Id, slug);
        Assert.Equal(stem + "-2", await PromptCronSlug.ResolveAsync(db, site.Id, slug, "New article", default));
    }

    [Fact]
    public async Task DoesNotPublishDuplicateBodyUnderAnotherSlug()
    {
        using var db = TestData.CreateDb();
        var site = TestData.AddWebsite(db, "eskipano", isDefault: true);
        var original = TestData.AddPost(db, site.Id, "example");
        original.ContentEn = "<p>One two three four five six seven eight nine ten</p>";
        db.SaveChanges();
        await Assert.ThrowsAsync<PromptCronProviderException>(() =>
            PromptCronSlug.ResolveAsync(db, site.Id, "example", "One two three four five six seven eight nine ten", default));
    }
}
