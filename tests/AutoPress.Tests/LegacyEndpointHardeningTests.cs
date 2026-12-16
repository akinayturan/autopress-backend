using AutoPress.Api.Server.Controllers;
using AutoPress.Api.Server.Utils;
using AutoPress.Models.Pages;
using AutoPress.Models.Posts;
using AutoPress.Storage;
using Microsoft.AspNetCore.Mvc;

namespace AutoPress.Tests;

/// <summary>
/// Regression coverage for the anonymous legacy endpoints: Eski Pano's existing
/// public behaviour must keep working, while anonymous callers can no longer
/// request non-public content by numeric id, slug, status or publishedOnly.
/// </summary>
public sealed class LegacyEndpointHardeningTests
{
    private static (
        AppDbContext Db,
        PostsController Posts,
        PagesController Pages,
        long EskiPanoId,
        long BilgiotuId) CreateFixture()
    {
        var db = TestData.CreateDb();
        var (websites, _, posts, pages) = TestData.CreateServices(db);

        var eskiPano = TestData.AddWebsite(db, TestData.EskiPanoKey, isDefault: true);
        var bilgiotu = TestData.AddWebsite(db, TestData.BilgiotuKey);

        return (db, new PostsController(posts), new PagesController(pages), eskiPano.Id, bilgiotu.Id);
    }

    [Fact]
    public async Task AnonList_NoParameters_StillReturnsPublishedOfDefaultSite_IncludingDueScheduled()
    {
        var (db, controller, _, eskiPanoId, _) = CreateFixture();
        var published = TestData.AddPost(db, eskiPanoId, "yayinda");
        var due = TestData.AddPost(db, eskiPanoId, "vadesi-gelmis", PostStatus.Scheduled, DateTimeOffset.UtcNow.AddHours(-1));
        TestData.AddPost(db, eskiPanoId, "taslak", PostStatus.Draft);
        TestData.AddPost(db, eskiPanoId, "gelecek", PostStatus.Scheduled, DateTimeOffset.UtcNow.AddDays(10));

        TestData.AttachContext(controller);
        var page = await controller.List(
            category: null, tag: null, publishedOnly: false, postType: null, status: null,
            publishedDate: null, includeContent: false, summaryOnly: true, take: null,
            archive: null, languageCode: null, websiteId: null, cancellationToken: default);

        Assert.Equal(2, page.itemCount);
        Assert.Equal(
            new[] { published.Id, due.Id }.OrderBy(id => id),
            page.data.Select(post => post.Id).OrderBy(id => id));
    }

    [Fact]
    public async Task AnonList_CannotWidenVisibilityWithPublishedOnlyOrStatusParameters()
    {
        var (db, controller, _, eskiPanoId, _) = CreateFixture();
        TestData.AddPost(db, eskiPanoId, "yayinda");
        TestData.AddPost(db, eskiPanoId, "taslak", PostStatus.Draft);
        TestData.AddPost(db, eskiPanoId, "arsivlenmis", PostStatus.Archived);

        TestData.AttachContext(controller);

        var explicitAll = await controller.List(
            category: null, tag: null, publishedOnly: false, postType: null, status: null,
            publishedDate: null, includeContent: false, summaryOnly: true, take: null,
            archive: null, languageCode: null, websiteId: null, cancellationToken: default);
        Assert.Equal(1, explicitAll.itemCount);

        var statusDraft = await controller.List(
            category: null, tag: null, publishedOnly: false, postType: null, status: PostStatus.Draft,
            publishedDate: null, includeContent: false, summaryOnly: true, take: null,
            archive: null, languageCode: null, websiteId: null, cancellationToken: default);
        Assert.Equal(1, statusDraft.itemCount);
        Assert.All(statusDraft.data, post => Assert.Equal(PostStatus.Published, post.Status));
    }

    [Fact]
    public async Task AdminList_CanStillSeeDrafts_ThroughStatusFilter()
    {
        var (db, controller, _, eskiPanoId, _) = CreateFixture();
        var draft = TestData.AddPost(db, eskiPanoId, "taslak", PostStatus.Draft);

        TestData.AttachContext(controller, TestData.AdminPrincipal());
        var page = await controller.List(
            category: null, tag: null, publishedOnly: false, postType: null, status: PostStatus.Draft,
            publishedDate: null, includeContent: false, summaryOnly: true, take: null,
            archive: null, languageCode: null, websiteId: null, cancellationToken: default);

        Assert.Equal(1, page.itemCount);
        Assert.Equal(draft.Id, page.data.Single().Id);
    }

    [Fact]
    public async Task AnonCannotReadBilgiotuDraft_OrEskiPanoDraft_ByNumericId()
    {
        var (db, controller, _, eskiPanoId, bilgiotuId) = CreateFixture();
        var eskiDraft = TestData.AddPost(db, eskiPanoId, "eski-taslak", PostStatus.Draft);
        var bilgiotuDraft = TestData.AddPost(db, bilgiotuId, "bilgiotu-taslak", PostStatus.Draft);
        var bilgiotuPublished = TestData.AddPost(db, bilgiotuId, "bilgiotu-yayinda");

        TestData.AttachContext(controller);

        Assert.IsType<NotFoundResult>((await controller.Get(eskiDraft.Id, null, default)).Result);
        Assert.IsType<NotFoundResult>((await controller.Get(bilgiotuDraft.Id, null, default)).Result);
        Assert.IsType<NotFoundResult>((await controller.Get(bilgiotuDraft.Id, bilgiotuId, default)).Result);

        var ok = await controller.Get(bilgiotuPublished.Id, bilgiotuId, default);
        Assert.IsType<OkObjectResult>(ok.Result);
    }

    [Fact]
    public async Task AdminCanReadDraft_ById()
    {
        var (db, controller, _, eskiPanoId, _) = CreateFixture();
        var draft = TestData.AddPost(db, eskiPanoId, "taslak", PostStatus.Draft);

        TestData.AttachContext(controller, TestData.AdminPrincipal());
        var result = await controller.Get(draft.Id, null, default);
        Assert.IsType<OkObjectResult>(result.Result);
    }

    [Fact]
    public async Task AnonPostBySlug_OnlyEverResolvesPublished()
    {
        var (db, controller, _, eskiPanoId, _) = CreateFixture();
        TestData.AddPost(db, eskiPanoId, "yayinda");
        TestData.AddPost(db, eskiPanoId, "taslak", PostStatus.Draft);

        TestData.AttachContext(controller);
        Assert.IsType<OkObjectResult>((await controller.Get("yayinda", null, default)).Result);
        Assert.IsType<NotFoundResult>((await controller.Get("taslak", null, default)).Result);
    }

    [Fact]
    public async Task AnonCount_IsAlwaysPublishedOnly()
    {
        var (db, controller, _, eskiPanoId, _) = CreateFixture();
        TestData.AddPost(db, eskiPanoId, "yayinda");
        TestData.AddPost(db, eskiPanoId, "taslak", PostStatus.Draft);

        TestData.AttachContext(controller);
        var anon = await controller.Count(publishedOnly: false, postType: null, websiteId: null, cancellationToken: default);
        Assert.Equal(1, anon.Count);

        TestData.AttachContext(controller, TestData.AdminPrincipal());
        var admin = await controller.Count(publishedOnly: false, postType: null, websiteId: null, cancellationToken: default);
        Assert.Equal(2, admin.Count);
    }

    [Fact]
    public async Task AnonList_SiteScopedWebsiteId_OnlyReturnsThatSitesPublishedContent()
    {
        var (db, controller, _, eskiPanoId, bilgiotuId) = CreateFixture();
        TestData.AddPost(db, bilgiotuId, "ortak-yazi");
        TestData.AddPost(db, bilgiotuId, "ortak-taslak", PostStatus.Draft);
        TestData.AddPost(db, eskiPanoId, "ortak-yazi");

        TestData.AttachContext(controller);
        var page = await controller.List(
            category: null, tag: null, publishedOnly: false, postType: null, status: null,
            publishedDate: null, includeContent: false, summaryOnly: true, take: null,
            archive: null, languageCode: null, websiteId: bilgiotuId, cancellationToken: default);

        var post = Assert.Single(page.data);
        Assert.Equal(bilgiotuId, post.WebsiteId);
    }

    [Fact]
    public async Task Pages_AnonListAndLookups_NeverExposeDrafts()
    {
        var (db, _, controller, eskiPanoId, bilgiotuId) = CreateFixture();
        var publishedPage = TestData.AddPage(db, bilgiotuId, "iletisim");
        TestData.AddPage(db, bilgiotuId, "gizli-sayfa", PostStatus.Draft);
        var oldPage = TestData.AddPage(db, eskiPanoId, "hakkinda");

        TestData.AttachContext(controller);

        var list = await controller.List(publishedOnly: false, includeContent: false, websiteId: bilgiotuId, cancellationToken: default);
        Assert.Equal(1, list.itemCount);
        Assert.Equal(publishedPage.Id, list.data.Single().Id);

        var defaultList = await controller.List(publishedOnly: false, includeContent: false, websiteId: null, cancellationToken: default);
        Assert.Equal([oldPage.Id], defaultList.data.Select(page => page.Id));

        Assert.IsType<NotFoundResult>((await controller.GetBySlug("gizli-sayfa", bilgiotuId, default)).Result);
        Assert.IsType<NotFoundResult>((await controller.GetById(draftPageId(db, bilgiotuId), bilgiotuId, default)).Result);
    }

    [Fact]
    public async Task Pages_AdminCanReadDraft_BySlugAndId()
    {
        var (db, _, controller, _, bilgiotuId) = CreateFixture();
        var draft = TestData.AddPage(db, bilgiotuId, "taslak-sayfa", PostStatus.Draft);

        TestData.AttachContext(controller, TestData.AdminPrincipal());
        Assert.IsType<OkObjectResult>((await controller.GetBySlug("taslak-sayfa", bilgiotuId, default)).Result);
        Assert.IsType<OkObjectResult>((await controller.GetById(draft.Id, bilgiotuId, default)).Result);
    }

    private static long draftPageId(AppDbContext db, long websiteId)
        => db.Pages.Single(page => page.WebsiteId == websiteId && page.Slug == "gizli-sayfa").Id;
}
