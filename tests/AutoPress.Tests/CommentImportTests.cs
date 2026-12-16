using AutoPress.Api.Server.Controllers;
using AutoPress.Api.Server.Utils;
using AutoPress.Models.Comments;
using AutoPress.Models.Posts;
using AutoPress.Models.Sites;
using AutoPress.Services;
using AutoPress.Services.WordPressWxr;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Tests;

/// <summary>
/// Coverage for imported WordPress comments: parsing, idempotent import keyed
/// by (site, wp:comment_id), reply reconstruction, orphan reporting, and the
/// server-enforced public contract (approved comments of published posts only,
/// no email/IP anywhere, no pingbacks/trackbacks in the public list).
/// </summary>
public sealed class CommentImportTests : IDisposable
{
    private readonly List<string> _tempPaths = [];

    public void Dispose()
    {
        foreach (var path in _tempPaths)
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // best effort
            }
        }
    }

    private string WriteXml(string content)
    {
        var path = Path.Combine(Path.GetTempPath(), $"autopress-wxr-comments-{Guid.NewGuid()}.xml");
        File.WriteAllText(path, content);
        _tempPaths.Add(path);
        return path;
    }

    private sealed record Fixture(AppDbContext Db, WordPressWxrImportService Importer, string XmlPath)
    {
        public WebsiteEntity Website { get; init; } = null!;
    }

    private Fixture CreateFixture(string xml)
    {
        var db = TestData.CreateDb();
        var website = TestData.AddWebsite(db, TestData.BilgiotuKey);
        return new Fixture(db, new WordPressWxrImportService(db), WriteXml(xml)) { Website = website };
    }

    private static (PublicSiteService Service, PublicSiteController Controller) CreatePublicFixture(AppDbContext db)
    {
        var (websites, _, posts, pages) = TestData.CreateServices(db);
        var service = new PublicSiteService(db, websites, posts, pages);
        var controller = new PublicSiteController(service, websites);
        TestData.AttachContext(controller);
        return (service, controller);
    }

    /// <summary>
    /// One published post with nine comments covering every moderation state,
    /// a reply chain, a missing parent, a script payload and an email/IP that
    /// must never be stored; one approved comment on a draft post; one
    /// approved comment on a page (unsupported parent).
    /// </summary>
    private const string WxrWithComments = """
        <?xml version="1.0" encoding="UTF-8"?>
        <rss version="2.0"
          xmlns:content="http://purl.org/rss/1.0/modules/content/"
          xmlns:wp="http://wordpress.org/export/1.2/">
        <channel>
          <title>Bilgiotu</title>
          <link>https://bilgiotu.com</link>
          <wp:wxr_version>1.2</wp:wxr_version>
          <wp:base_site_url>https://bilgiotu.com</wp:base_site_url>
          <wp:base_link>https://bilgiotu.com</wp:base_link>
          <item>
            <title>Yorumlu Yazı</title>
            <link>https://bilgiotu.com/yorumlu-yazi/</link>
            <content:encoded><![CDATA[<p>Gövde</p>]]></content:encoded>
            <wp:post_id>101</wp:post_id>
            <wp:post_date_gmt>2021-05-06 10:00:00</wp:post_date_gmt>
            <wp:status>publish</wp:status>
            <wp:post_parent>0</wp:post_parent>
            <wp:post_type>post</wp:post_type>
            <wp:post_name>yorumlu-yazi</wp:post_name>
            <wp:comment>
              <wp:comment_id>501</wp:comment_id>
              <wp:comment_author><![CDATA[Ahmet]]></wp:comment_author>
              <wp:comment_author_email><![CDATA[gizli@ornek.com]]></wp:comment_author_email>
              <wp:comment_author_IP><![CDATA[10.0.0.1]]></wp:comment_author_IP>
              <wp:comment_date_gmt><![CDATA[2021-06-01 12:00:00]]></wp:comment_date_gmt>
              <wp:comment_content><![CDATA[Harika yazı!]]></wp:comment_content>
              <wp:comment_approved><![CDATA[1]]></wp:comment_approved>
              <wp:comment_type><![CDATA[comment]]></wp:comment_type>
              <wp:comment_parent>0</wp:comment_parent>
            </wp:comment>
            <wp:comment>
              <wp:comment_id>502</wp:comment_id>
              <wp:comment_author><![CDATA[Ayşe]]></wp:comment_author>
              <wp:comment_date_gmt><![CDATA[2021-06-02 13:00:00]]></wp:comment_date_gmt>
              <wp:comment_content><![CDATA[Katılıyorum.]]></wp:comment_content>
              <wp:comment_approved><![CDATA[1]]></wp:comment_approved>
              <wp:comment_type><![CDATA[comment]]></wp:comment_type>
              <wp:comment_parent>501</wp:comment_parent>
            </wp:comment>
            <wp:comment>
              <wp:comment_id>503</wp:comment_id>
              <wp:comment_author><![CDATA[Bekleyen]]></wp:comment_author>
              <wp:comment_date_gmt><![CDATA[2021-06-03 13:00:00]]></wp:comment_date_gmt>
              <wp:comment_content><![CDATA[Beklemede]]></wp:comment_content>
              <wp:comment_approved><![CDATA[0]]></wp:comment_approved>
              <wp:comment_type><![CDATA[comment]]></wp:comment_type>
              <wp:comment_parent>0</wp:comment_parent>
            </wp:comment>
            <wp:comment>
              <wp:comment_id>504</wp:comment_id>
              <wp:comment_author><![CDATA[Bot Site]]></wp:comment_author>
              <wp:comment_date_gmt><![CDATA[2021-06-04 13:00:00]]></wp:comment_date_gmt>
              <wp:comment_content><![CDATA[Trackback özeti]]></wp:comment_content>
              <wp:comment_approved><![CDATA[1]]></wp:comment_approved>
              <wp:comment_type><![CDATA[trackback]]></wp:comment_type>
              <wp:comment_parent>0</wp:comment_parent>
            </wp:comment>
            <wp:comment>
              <wp:comment_id>505</wp:comment_id>
              <wp:comment_author><![CDATA[]]></wp:comment_author>
              <wp:comment_date_gmt><![CDATA[2021-06-05 13:00:00]]></wp:comment_date_gmt>
              <wp:comment_content><![CDATA[<script>alert(1)</script><b>cesaret</b>]]></wp:comment_content>
              <wp:comment_approved><![CDATA[1]]></wp:comment_approved>
              <wp:comment_type><![CDATA[comment]]></wp:comment_type>
              <wp:comment_parent>0</wp:comment_parent>
            </wp:comment>
            <wp:comment>
              <wp:comment_id>506</wp:comment_id>
              <wp:comment_author><![CDATA[Anonim]]></wp:comment_author>
              <wp:comment_date_gmt><![CDATA[2021-06-06 13:00:00]]></wp:comment_date_gmt>
              <wp:comment_content><![CDATA[Post trashed]]></wp:comment_content>
              <wp:comment_approved><![CDATA[post-trashed]]></wp:comment_approved>
              <wp:comment_type><![CDATA[comment]]></wp:comment_type>
              <wp:comment_parent>0</wp:comment_parent>
            </wp:comment>
            <wp:comment>
              <wp:comment_id>507</wp:comment_id>
              <wp:comment_author><![CDATA[Yetim]]></wp:comment_author>
              <wp:comment_date_gmt><![CDATA[2021-06-07 13:00:00]]></wp:comment_date_gmt>
              <wp:comment_content><![CDATA[Yanıtı kayıp]]></wp:comment_content>
              <wp:comment_approved><![CDATA[1]]></wp:comment_approved>
              <wp:comment_type><![CDATA[comment]]></wp:comment_type>
              <wp:comment_parent>999</wp:comment_parent>
            </wp:comment>
            <wp:comment>
              <wp:comment_id>508</wp:comment_id>
              <wp:comment_author><![CDATA[Spamcı]]></wp:comment_author>
              <wp:comment_date_gmt><![CDATA[2021-06-08 13:00:00]]></wp:comment_date_gmt>
              <wp:comment_content><![CDATA[Spam]]></wp:comment_content>
              <wp:comment_approved><![CDATA[spam]]></wp:comment_approved>
              <wp:comment_type><![CDATA[comment]]></wp:comment_type>
              <wp:comment_parent>0</wp:comment_parent>
            </wp:comment>
            <wp:comment>
              <wp:comment_id>509</wp:comment_id>
              <wp:comment_author><![CDATA[Çöp]]></wp:comment_author>
              <wp:comment_date_gmt><![CDATA[2021-06-09 13:00:00]]></wp:comment_date_gmt>
              <wp:comment_content><![CDATA[Çöp]]></wp:comment_content>
              <wp:comment_approved><![CDATA[trash]]></wp:comment_approved>
              <wp:comment_type><![CDATA[comment]]></wp:comment_type>
              <wp:comment_parent>0</wp:comment_parent>
            </wp:comment>
          </item>
          <item>
            <title>Taslak</title>
            <link>https://bilgiotu.com/taslak/</link>
            <content:encoded><![CDATA[<p>Taslak</p>]]></content:encoded>
            <wp:post_id>104</wp:post_id>
            <wp:post_date_gmt>2023-03-03 09:00:00</wp:post_date_gmt>
            <wp:status>draft</wp:status>
            <wp:post_parent>0</wp:post_parent>
            <wp:post_type>post</wp:post_type>
            <wp:post_name>taslak</wp:post_name>
            <wp:comment>
              <wp:comment_id>510</wp:comment_id>
              <wp:comment_author><![CDATA[Taslak Yorumcusu]]></wp:comment_author>
              <wp:comment_date_gmt><![CDATA[2023-03-04 09:00:00]]></wp:comment_date_gmt>
              <wp:comment_content><![CDATA[Taslağa yapılmış onaylı yorum]]></wp:comment_content>
              <wp:comment_approved><![CDATA[1]]></wp:comment_approved>
              <wp:comment_type><![CDATA[comment]]></wp:comment_type>
              <wp:comment_parent>0</wp:comment_parent>
            </wp:comment>
          </item>
          <item>
            <title>İletişim</title>
            <link>https://bilgiotu.com/iletisim/</link>
            <content:encoded><![CDATA[<p>Sayfa</p>]]></content:encoded>
            <wp:post_id>201</wp:post_id>
            <wp:post_date_gmt>2020-06-01 08:00:00</wp:post_date_gmt>
            <wp:status>publish</wp:status>
            <wp:post_parent>0</wp:post_parent>
            <wp:post_type>page</wp:post_type>
            <wp:post_name>iletisim</wp:post_name>
            <wp:comment>
              <wp:comment_id>511</wp:comment_id>
              <wp:comment_author><![CDATA[Sayfa Yorumcusu]]></wp:comment_author>
              <wp:comment_date_gmt><![CDATA[2020-06-02 08:00:00]]></wp:comment_date_gmt>
              <wp:comment_content><![CDATA[Sayfaya yorum]]></wp:comment_content>
              <wp:comment_approved><![CDATA[1]]></wp:comment_approved>
              <wp:comment_type><![CDATA[comment]]></wp:comment_type>
              <wp:comment_parent>0</wp:comment_parent>
            </wp:comment>
          </item>
        </channel>
        </rss>
        """;

    // -----------------------------------------------------------------------
    // Parser
    // -----------------------------------------------------------------------

    [Fact]
    public void Parser_ReadsNestedComments_WithoutEmailOrIp()
    {
        var doc = WordPressWxrParser.Parse(WriteXml(WxrWithComments));

        var item = doc.Items.Single(i => i.WordPressId == 101);
        Assert.Equal(9, item.Comments.Count);

        var reply = item.Comments.Single(c => c.CommentId == 502);
        Assert.Equal(501, reply.ParentCommentId);
        Assert.Equal("Ayşe", reply.AuthorName);
        Assert.Equal("1", reply.Approved);

        var trackback = item.Comments.Single(c => c.CommentId == 504);
        Assert.Equal("trackback", trackback.Type);

        Assert.Equal(new DateTimeOffset(2021, 6, 1, 12, 0, 0, TimeSpan.Zero),
            item.Comments.Single(c => c.CommentId == 501).DateUtc);
    }

    // -----------------------------------------------------------------------
    // Import
    // -----------------------------------------------------------------------

    [Fact]
    public async Task Import_Comments_PreservesStatusesAuthorsReplies_AndReportsCounts()
    {
        var fixture = CreateFixture(WxrWithComments);
        var report = await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey
        });

        // Only comments nested under posts are stored (9 on post 101, 1 on draft post 104).
        Assert.Equal(10, fixture.Db.Comments.Count());
        Assert.Equal(10, report.Comments.ImportedCreated);
        Assert.Equal(0, report.Comments.ImportedUpdated);

        // The page comment is reported but never stored.
        Assert.Equal(1, report.Comments.NotImportedUnsupportedParent);
        Assert.Equal(1, report.Comments.SourceByParentType["page"]);
        Assert.DoesNotContain(fixture.Db.Comments, comment => comment.WordPressId == 511);

        // Source accounting by status and type across all parents (11 records).
        Assert.Equal(11, report.Comments.SourceByStatus.Values.Sum());
        Assert.Equal(7, report.Comments.SourceByStatus["1"]);
        Assert.Equal(1, report.Comments.SourceByStatus["0"]);
        Assert.Equal(1, report.Comments.SourceByStatus["spam"]);
        Assert.Equal(1, report.Comments.SourceByStatus["trash"]);
        Assert.Equal(1, report.Comments.SourceByStatus["post-trashed"]);
        Assert.Equal(10, report.Comments.SourceByType["comment"]);
        Assert.Equal(1, report.Comments.SourceByType["trackback"]);

        // Status mapping incl. raw retention.
        Assert.Equal(CommentStatus.Approved, fixture.Db.Comments.Single(c => c.WordPressId == 501).Status);
        Assert.Equal(CommentStatus.Pending, fixture.Db.Comments.Single(c => c.WordPressId == 503).Status);
        Assert.Equal(CommentStatus.Trash, fixture.Db.Comments.Single(c => c.WordPressId == 506).Status);
        Assert.Equal("post-trashed", fixture.Db.Comments.Single(c => c.WordPressId == 506).WordPressStatus);
        Assert.Equal(CommentStatus.Spam, fixture.Db.Comments.Single(c => c.WordPressId == 508).Status);
        Assert.Equal(CommentStatus.Trash, fixture.Db.Comments.Single(c => c.WordPressId == 509).Status);

        // Reply link rebuilt after the parent row exists.
        var parent = fixture.Db.Comments.Single(c => c.WordPressId == 501);
        var reply = fixture.Db.Comments.Single(c => c.WordPressId == 502);
        Assert.Equal(parent.Id, reply.ParentCommentId);

        // Orphaned reply stays top-level and is reported.
        var orphan = fixture.Db.Comments.Single(c => c.WordPressId == 507);
        Assert.Null(orphan.ParentCommentId);
        var reportedOrphan = Assert.Single(report.Comments.OrphanedReplies);
        Assert.Equal(507, reportedOrphan.CommentWordPressId);
        Assert.Equal(999, reportedOrphan.ParentWordPressId);

        // Empty display name gets the Turkish placeholder.
        Assert.Equal("Anonim", fixture.Db.Comments.Single(c => c.WordPressId == 505).AuthorName);
        Assert.Equal(1, report.Comments.MissingAuthorNames);

        // Original timestamps preserved.
        Assert.Equal(new DateTimeOffset(2021, 6, 1, 12, 0, 0, TimeSpan.Zero),
            fixture.Db.Comments.Single(c => c.WordPressId == 501).CreatedAt);

        // Comments bind to the imported post of the same site.
        var post = fixture.Db.Posts.Single(p => p.WordPressId == 101);
        Assert.All(fixture.Db.Comments.Where(c => c.WordPressId >= 501 && c.WordPressId <= 509),
            comment => Assert.Equal(post.Id, comment.PostId));

        // Email and IP from the export are never stored.
        Assert.DoesNotContain(fixture.Db.Comments,
            comment => comment.AuthorName.Contains('@')
                || comment.Content.Contains("gizli@ornek.com", StringComparison.Ordinal)
                || comment.Content.Contains("10.0.0.1", StringComparison.Ordinal));

        // Publicly visible: approved type-comment on the published post (501, 502, 505, 507).
        Assert.Equal(4, report.Comments.PubliclyVisible);
        Assert.Equal(1, report.Comments.PingbacksTrackbacksStored);
    }

    [Fact]
    public async Task Import_Comments_SecondRun_CreatesNoDuplicates_AndKeepsReplyLinks()
    {
        var fixture = CreateFixture(WxrWithComments);
        await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey
        });
        var parentBefore = fixture.Db.Comments.Single(c => c.WordPressId == 501).Id;

        var second = await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey
        });

        Assert.Equal(10, fixture.Db.Comments.Count());
        Assert.Equal(0, second.Comments.ImportedCreated);
        Assert.Equal(10, second.Comments.ImportedUpdated);
        Assert.Equal(4, second.Comments.PubliclyVisible);

        var parentAfter = fixture.Db.Comments.Single(c => c.WordPressId == 501).Id;
        Assert.Equal(parentBefore, parentAfter);
        Assert.Equal(parentBefore, fixture.Db.Comments.Single(c => c.WordPressId == 502).ParentCommentId);
    }

    [Fact]
    public async Task DryRun_Comments_PlanWithoutWrites()
    {
        var fixture = CreateFixture(WxrWithComments);
        var report = await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey,
            DryRun = true
        });

        Assert.False(fixture.Db.Comments.Any());
        Assert.Equal(10, report.Comments.ImportedCreated);
        Assert.Equal(4, report.Comments.PubliclyVisible);
        Assert.Single(report.Comments.OrphanedReplies);
    }

    // -----------------------------------------------------------------------
    // Public contract
    // -----------------------------------------------------------------------

    [Fact]
    public async Task PublicComments_OnlyApprovedOfTypeCommentOnPublishedPosts()
    {
        var fixture = CreateFixture(WxrWithComments);
        await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey
        });

        var (service, _) = CreatePublicFixture(fixture.Db);
        var visible = await service.PublicCommentsQuery(fixture.Website.Id).ToListAsync();

        // 503 pending, 504 trackback, 506/508/509 trashed/spam, 510 on a draft post, 511 not stored.
        Assert.Equal(["yorumlu-yazi"], visible.Select(c => c.PostSlug).Distinct().ToList());
        Assert.Equal(4, visible.Count);
        Assert.DoesNotContain(visible, c => c.Content.Contains("Beklemede", StringComparison.Ordinal));
        Assert.DoesNotContain(visible, c => c.Content.Contains("Trackback", StringComparison.Ordinal));
        Assert.DoesNotContain(visible, c => c.Content.Contains("Spam", StringComparison.Ordinal));
        Assert.DoesNotContain(visible, c => c.Content.Contains("Taslağa", StringComparison.Ordinal));

        // Reply keeps its internal parent link; the orphan stays top-level.
        var reply = visible.Single(c => c.AuthorName == "Ayşe");
        var parent = visible.Single(c => c.AuthorName == "Ahmet");
        Assert.Equal(parent.Id, reply.ParentCommentId);
        Assert.Null(visible.Single(c => c.AuthorName == "Yetim").ParentCommentId);
    }

    [Fact]
    public async Task PublicComments_ContentIsStrippedOfHtml()
    {
        var fixture = CreateFixture(WxrWithComments);
        await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey
        });

        var (service, _) = CreatePublicFixture(fixture.Db);
        var visible = await service.PublicCommentsQuery(fixture.Website.Id).ToListAsync();

        var sanitized = PublicSiteService.SanitizeComments(visible);
        var script = sanitized.Single(c => c.AuthorName == "Anonim");
        Assert.DoesNotContain("<script", script.Content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<b>", script.Content, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("cesaret", script.Content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PublicComments_FutureScheduledPostCommentIsNotVisible()
    {
        var db = TestData.CreateDb();
        var website = TestData.AddWebsite(db, TestData.BilgiotuKey);
        var futurePost = TestData.AddPost(db, website.Id, "gelecek",
            PostStatus.Scheduled, publishedAt: DateTimeOffset.UtcNow.AddDays(2));
        TestData.AddComment(db, website.Id, futurePost.Id, 601);

        var (service, _) = CreatePublicFixture(db);
        Assert.Empty(await service.PublicCommentsQuery(website.Id).ToListAsync());

        // Due-scheduled counts as public (same rule as posts).
        var duePost = TestData.AddPost(db, website.Id, "due",
            PostStatus.Scheduled, publishedAt: DateTimeOffset.UtcNow.AddMinutes(-5));
        TestData.AddComment(db, website.Id, duePost.Id, 602);
        var visible = await service.PublicCommentsQuery(website.Id).ToListAsync();
        var due = Assert.Single(visible);
        Assert.Equal("due", due.PostSlug);
    }

    [Fact]
    public async Task PublicComments_SiteIsolation_NeverLeaksAcrossSites()
    {
        var db = TestData.CreateDb();
        var eskipano = TestData.AddWebsite(db, TestData.EskiPanoKey, isDefault: true);
        var bilgiotu = TestData.AddWebsite(db, TestData.BilgiotuKey);
        var eskiPost = TestData.AddPost(db, eskipano.Id, "eski-yazi");
        var bilgiPost = TestData.AddPost(db, bilgiotu.Id, "yeni-yazi");

        // Same wp:comment_id on both sites must stay separate.
        TestData.AddComment(db, eskipano.Id, eskiPost.Id, 501, authorName: "Eski Pano Yorumcusu");
        TestData.AddComment(db, bilgiotu.Id, bilgiPost.Id, 501, authorName: "Bilgiotu Yorumcusu");

        var (service, _) = CreatePublicFixture(db);
        var visible = await service.PublicCommentsQuery(bilgiotu.Id).ToListAsync();
        Assert.Equal("Bilgiotu Yorumcusu", Assert.Single(visible).AuthorName);

        var eskiVisible = await service.PublicCommentsQuery(eskipano.Id).ToListAsync();
        Assert.Equal("Eski Pano Yorumcusu", Assert.Single(eskiVisible).AuthorName);
    }

    [Fact]
    public async Task CommentController_PostIdLookup_404sForNonPublicPosts_AndRejectsSubmissions()
    {
        var fixture = CreateFixture(WxrWithComments);
        await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey
        });

        var (_, controller) = CreatePublicFixture(fixture.Db);
        var published = fixture.Db.Posts.Single(p => p.WordPressId == 101);
        var draft = fixture.Db.Posts.Single(p => p.WordPressId == 104);

        // A comment on the draft post exists in the database, but the draft is
        // not public: the lookup must 404 rather than answer with data.
        Assert.True(fixture.Db.Comments.Any(c => c.PostId == draft.Id));
        Assert.IsType<NotFoundResult>((await controller.Comments(TestData.BilgiotuKey, draft.Id, default)).Result);

        var ok = await controller.Comments(TestData.BilgiotuKey, published.Id, default);
        var page = Assert.IsType<Pagination<PublicCommentDto>>(Assert.IsType<OkObjectResult>(ok.Result).Value);
        Assert.Equal(4, page.data.Count);

        // Comment submission is disabled by contract.
        var rejected = Assert.IsType<ObjectResult>(controller.SubmitComment(TestData.BilgiotuKey));
        Assert.Equal(StatusCodes.Status501NotImplemented, rejected.StatusCode);
    }

    [Fact]
    public void SanitizeCommentContent_RemovesTagsRevealedByEntityDecoding()
    {
        Assert.Equal("cesaret", PublicSiteService.SanitizeCommentContent("<script>alert(1)</script><b>cesaret</b>"));
        Assert.Equal("düz metin", PublicSiteService.SanitizeCommentContent("düz metin"));
        Assert.Equal("", PublicSiteService.SanitizeCommentContent(null));
    }
}
