using AutoPress.Api.Server.Controllers;
using AutoPress.Api.Server.Utils;
using AutoPress.Models.Posts;
using AutoPress.Services;
using AutoPress.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Tests;

/// <summary>
/// Regression coverage for the site-scoped public read contract used by the
/// Bilgiotu Astro frontend: strict site-key resolution, no fallback to the
/// default (Eski Pano) website, and server-enforced public visibility.
/// </summary>
public sealed class PublicSiteContractTests
{
    private static (AppDbContext Db, PublicSiteController Controller, PublicSiteService Service) CreateFixture()
    {
        var db = TestData.CreateDb();
        var (websites, _, posts, pages) = TestData.CreateServices(db);
        var service = new PublicSiteService(db, websites, posts, pages);
        var controller = new PublicSiteController(service, websites);
        TestData.AttachContext(controller);
        return (db, controller, service);
    }

    [Fact]
    public async Task UnknownSiteKey_ResolvesToNull_AndEveryRouteReturns404()
    {
        var (db, controller, service) = CreateFixture();
        TestData.AddWebsite(db, TestData.EskiPanoKey, isDefault: true);
        TestData.AddWebsite(db, TestData.BilgiotuKey);

        Assert.Null(await service.ResolveSiteIdAsync("olmayan-site"));

        Assert.IsType<NotFoundResult>((await controller.Site("olmayan-site", default)).Result);
        Assert.IsType<NotFoundResult>((await controller.Posts("olmayan-site", null, null, null, false, default)).Result);
        Assert.IsType<NotFoundResult>((await controller.PostCount("olmayan-site", null, null, default)).Result);
        Assert.IsType<NotFoundResult>((await controller.PostSearch("olmayan-site", "herhangi", default)).Result);
        Assert.IsType<NotFoundResult>((await controller.PostBy("olmayan-site", "bir-slug", null, default)).Result);
        Assert.IsType<NotFoundResult>((await controller.RecentPosts("olmayan-site", 5, default)).Result);
        Assert.IsType<NotFoundResult>((await controller.Archives("olmayan-site", 12, default)).Result);
        Assert.IsType<NotFoundResult>((await controller.Pages("olmayan-site", false, false, default)).Result);
        Assert.IsType<NotFoundResult>((await controller.PageBy("olmayan-site", "bir-sayfa", default)).Result);
        Assert.IsType<NotFoundResult>((await controller.Categories("olmayan-site", default)).Result);
        Assert.IsType<NotFoundResult>((await controller.Tags("olmayan-site", default)).Result);
        Assert.IsType<NotFoundResult>((await controller.Comments("olmayan-site", null, default)).Result);
    }

    [Fact]
    public async Task InactiveSiteKey_ResolvesToNull_AndNeverFallsBackToDefault()
    {
        var (db, controller, service) = CreateFixture();
        TestData.AddWebsite(db, TestData.EskiPanoKey, isDefault: true);
        TestData.AddWebsite(db, "duraklatilmis", isActive: false);

        Assert.Null(await service.ResolveSiteIdAsync("duraklatilmis"));
        Assert.IsType<NotFoundResult>((await controller.Posts("duraklatilmis", null, null, null, false, default)).Result);
    }

    [Fact]
    public async Task EmptySiteKey_ResolvesToNull()
    {
        var (db, _, service) = CreateFixture();
        TestData.AddWebsite(db, TestData.EskiPanoKey, isDefault: true);

        Assert.Null(await service.ResolveSiteIdAsync("   "));
    }

    [Fact]
    public async Task OverlappingSlug_ReturnsEachSitesOwnContent()
    {
        var (db, _, service) = CreateFixture();
        var eskiPano = TestData.AddWebsite(db, TestData.EskiPanoKey, isDefault: true);
        var bilgiotu = TestData.AddWebsite(db, TestData.BilgiotuKey);

        TestData.AddPost(db, bilgiotu.Id, "ortak-yazi", titleTr: "Bilgiotu yazısı");
        TestData.AddPost(db, eskiPano.Id, "ortak-yazi", titleTr: "Eski Pano yazısı");

        var bilgiotuPost = await service.FindPostBySlugAsync(bilgiotu.Id, "ortak-yazi");
        var eskiPanoPost = await service.FindPostBySlugAsync(eskiPano.Id, "ortak-yazi");

        Assert.NotNull(bilgiotuPost);
        Assert.NotNull(eskiPanoPost);
        Assert.Equal("Bilgiotu yazısı", bilgiotuPost.TitleTr);
        Assert.Equal("Eski Pano yazısı", eskiPanoPost.TitleTr);
        Assert.Equal(bilgiotu.Id, bilgiotuPost.WebsiteId);
        Assert.Equal(eskiPano.Id, eskiPanoPost.WebsiteId);

        var list = (await service.PostsQueryAsync(bilgiotu.Id)).ToList();
        Assert.Single(list);
        Assert.Equal(bilgiotu.Id, list.Single().WebsiteId);
    }

    [Fact]
    public async Task DraftPendingAndFutureContent_AreInvisibleInEveryPublicRoute()
    {
        var (db, controller, service) = CreateFixture();
        var bilgiotu = TestData.AddWebsite(db, TestData.BilgiotuKey);

        var published = TestData.AddPost(db, bilgiotu.Id, "yayinda", PostStatus.Published);
        var draft = TestData.AddPost(db, bilgiotu.Id, "taslak", PostStatus.Draft);
        var pending = TestData.AddPost(db, bilgiotu.Id, "bekleyen", PostStatus.Draft);
        var future = TestData.AddPost(
            db, bilgiotu.Id, "gelecek", PostStatus.Scheduled,
            publishedAt: DateTimeOffset.UtcNow.AddDays(30));
        var archived = TestData.AddPost(db, bilgiotu.Id, "arsiv", PostStatus.Archived);

        var list = (await service.PostsQueryAsync(bilgiotu.Id)).ToList();
        Assert.Equal(published.Id, list.Single().Id);

        Assert.Equal(1, await service.CountPostsAsync(bilgiotu.Id));
        Assert.Null(await service.FindPostBySlugAsync(bilgiotu.Id, "taslak"));
        Assert.Null(await service.FindPostBySlugAsync(bilgiotu.Id, "bekleyen"));
        Assert.Null(await service.FindPostBySlugAsync(bilgiotu.Id, "gelecek"));
        Assert.Null(await service.FindPostByIdAsync(bilgiotu.Id, draft.Id));
        Assert.Null(await service.FindPostByIdAsync(bilgiotu.Id, pending.Id));
        Assert.Null(await service.FindPostByIdAsync(bilgiotu.Id, future.Id));
        Assert.Null(await service.FindPostByIdAsync(bilgiotu.Id, archived.Id));

        var recent = await service.RecentPostsAsync(bilgiotu.Id, 10);
        Assert.Equal([published.Id], recent.Select(post => post.Id));

        var archives = await service.ArchivesAsync(bilgiotu.Id, 12);
        Assert.Equal(1, archives.Sum(archive => archive.Count));

        var countResult = await controller.PostCount(bilgiotu.Slug, null, null, default);
        Assert.Equal(1, Assert.IsType<OkObjectResult>(countResult.Result).Value is PostCountDto count ? count.Count : -1);

        var pageResult = await controller.Posts(bilgiotu.Slug, null, null, null, false, default);
        var page = Assert.IsType<Pagination<PostDto>>(Assert.IsType<OkObjectResult>(pageResult.Result).Value);
        Assert.Equal(1, page.itemCount);

        var byResult = await controller.PostBy(bilgiotu.Slug, "taslak", null, default);
        Assert.IsType<NotFoundResult>(byResult.Result);
        var byIdResult = await controller.PostBy(bilgiotu.Slug, null, draft.Id, default);
        Assert.IsType<NotFoundResult>(byIdResult.Result);
    }

    [Fact]
    public async Task DueScheduledContent_CountsAsPublic_MatchingExistingPublishedOnlyRules()
    {
        var (db, _, service) = CreateFixture();
        var bilgiotu = TestData.AddWebsite(db, TestData.BilgiotuKey);
        var due = TestData.AddPost(
            db, bilgiotu.Id, "vadesi-gelmis", PostStatus.Scheduled,
            publishedAt: DateTimeOffset.UtcNow.AddMinutes(-5));

        var list = (await service.PostsQueryAsync(bilgiotu.Id)).ToList();
        Assert.Equal(due.Id, list.Single().Id);
        Assert.Equal(1, await service.CountPostsAsync(bilgiotu.Id));
        Assert.NotNull(await service.FindPostByIdAsync(bilgiotu.Id, due.Id));
    }

    [Fact]
    public async Task Pages_ArePublishedOnlyAndSiteScoped()
    {
        var (db, controller, service) = CreateFixture();
        var eskiPano = TestData.AddWebsite(db, TestData.EskiPanoKey, isDefault: true);
        var bilgiotu = TestData.AddWebsite(db, TestData.BilgiotuKey);

        var published = TestData.AddPage(db, bilgiotu.Id, "iletisim", titleTr: "Bilgiotu İletişim");
        TestData.AddPage(db, bilgiotu.Id, "gizli-sayfa", PostStatus.Draft);
        TestData.AddPage(db, eskiPano.Id, "iletisim", titleTr: "Eski Pano İletişim");

        var list = await service.ListPagesAsync(bilgiotu.Id);
        Assert.Equal([published.Id], list.Select(page => page.Id));

        var bySlug = await service.FindPageBySlugAsync(bilgiotu.Id, "iletisim");
        Assert.Equal("Bilgiotu İletişim", bySlug?.TitleTr);
        Assert.Null(await service.FindPageBySlugAsync(bilgiotu.Id, "gizli-sayfa"));

        var pageResult = await controller.PageBy(bilgiotu.Slug, "gizli-sayfa", default);
        Assert.IsType<NotFoundResult>(pageResult.Result);
    }

    [Fact]
    public async Task PagesList_ExcludesNoindexByDefault_IncludeNoindexKeepsPublishedOnly()
    {
        var (db, controller, service) = CreateFixture();
        var bilgiotu = TestData.AddWebsite(db, TestData.BilgiotuKey);
        var language = TestData.AddLanguage(db, "tr");
        var normal = TestData.AddPage(db, bilgiotu.Id, "hakkinda");
        var noindex = TestData.AddPage(db, bilgiotu.Id, "baskent");
        var draft = TestData.AddPage(db, bilgiotu.Id, "taslak", PostStatus.Draft);
        db.SeoMetadata.Add(new AutoPress.Storage.Entities.SeoMetadataEntity
        {
            WebsiteId = bilgiotu.Id,
            EntityType = "page",
            EntityId = noindex.Id,
            LanguageId = language.Id,
            Robots = "noindex,follow",
            CreatedAt = DateTimeOffset.UtcNow
        });
        db.SaveChanges();

        var defaultList = await service.ListPagesAsync(bilgiotu.Id);
        Assert.Equal([normal.Id], defaultList.Select(page => page.Id));

        var withNoindex = await service.ListPagesAsync(bilgiotu.Id, includeNoindex: true);
        Assert.Equal(
            new[] { normal.Id, noindex.Id }.OrderBy(id => id),
            withNoindex.Select(page => page.Id).OrderBy(id => id));
        // includeNoindex never exposes drafts.
        Assert.DoesNotContain(withNoindex, page => page.Id == draft.Id);

        var controllerList = await controller.Pages(bilgiotu.Slug, false, includeNoindex: true, default);
        var page = Assert.IsType<Pagination<AutoPress.Models.Pages.PageDto>>(Assert.IsType<OkObjectResult>(controllerList.Result).Value);
        Assert.Equal(2, page.itemCount);
    }

    [Fact]
    public async Task CategoriesAndTags_CountOnlyPublicPosts_AndAreSiteScoped()
    {
        var (db, _, service) = CreateFixture();
        var bilgiotu = TestData.AddWebsite(db, TestData.BilgiotuKey);
        var eskiPano = TestData.AddWebsite(db, TestData.EskiPanoKey, isDefault: true);

        var category = TestData.AddCategory(db, bilgiotu.Id, "teknoloji");
        var tag = TestData.AddTag(db, bilgiotu.Id, "yapay-zeka");
        var otherCategory = TestData.AddCategory(db, eskiPano.Id, "teknoloji");

        var published = TestData.AddPost(db, bilgiotu.Id, "yayinli-yazi");
        TestData.AddPost(db, bilgiotu.Id, "taslak-yazi", PostStatus.Draft);
        TestData.AddPost(db, eskiPano.Id, "eski-pano-yazi");

        TestData.LinkCategory(db, published.Id, category.Id);
        TestData.LinkCategory(db, published.Id, otherCategory.Id);
        TestData.LinkTag(db, published.Id, tag.Id);

        var categories = await service.ListCategoriesAsync(bilgiotu.Id);
        var listed = Assert.Single(categories);
        Assert.Equal("teknoloji", listed.Slug);
        Assert.Equal(1, listed.PublishedPostCount);
        Assert.All(categories, c => Assert.NotEqual(otherCategory.Id, c.Id));

        var tags = await service.ListTagsAsync(bilgiotu.Id);
        var listedTag = Assert.Single(tags);
        Assert.Equal("yapay-zeka", listedTag.Slug);
        Assert.Equal(1, listedTag.PublishedPostCount);
    }

    [Fact]
    public async Task EmptySearch_ReturnsEmptyPage_WithoutTouchingContent()
    {
        var (db, controller, _) = CreateFixture();
        TestData.AddWebsite(db, TestData.BilgiotuKey);

        var result = await controller.PostSearch(TestData.BilgiotuKey, "  ", default);
        var page = Assert.IsType<Pagination<PostDto>>(Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(0, page.itemCount);
    }
}
