using AutoPress.Models.Posts;
using AutoPress.Services;
using AutoPress.Services.WordPressWxr;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Tests;

/// <summary>
/// Contract tests for the offline WordPress WXR importer: dry-run purity,
/// status mapping (non-public never becomes public), repeatable upserts by
/// WordPress id, slug-collision handling, reserved routes, media mapping,
/// and SEO extraction.
/// </summary>
public sealed class WxrImportTests : IDisposable
{
    private readonly List<string> _tempPaths = [];

    public void Dispose()
    {
        foreach (var path in _tempPaths)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
                else if (Directory.Exists(path))
                {
                    Directory.Delete(path, recursive: true);
                }
            }
            catch (IOException)
            {
                // Best-effort cleanup of temp fixtures.
            }
        }
    }

    private string WriteXml(string content)
    {
        var path = Path.Combine(Path.GetTempPath(), $"autopress-wxr-test-{Guid.NewGuid()}.xml");
        File.WriteAllText(path, content);
        _tempPaths.Add(path);
        return path;
    }

    private static string TempDir()
    {
        var path = Path.Combine(Path.GetTempPath(), $"autopress-wxr-test-{Guid.NewGuid()}");
        Directory.CreateDirectory(path);
        return path;
    }

    private sealed record Fixture(AppDbContext Db, WordPressWxrImportService Importer, string XmlPath)
    {
        public WebsiteEntity Website { get; init; } = null!;
    }

    private Fixture CreateFixture(string xml, string siteKey = TestData.BilgiotuKey)
    {
        var db = TestData.CreateDb();
        var website = TestData.AddWebsite(db, siteKey);
        return new Fixture(db, new WordPressWxrImportService(db), WriteXml(xml)) { Website = website };
    }

    /// <summary>
    /// A miniature WXR export exercising every mapping the importer claims:
    /// publish/pending/draft/future/password/trash statuses, a post↔page slug
    /// collision, a reserved route, an empty post_name, a missing thumbnail,
    /// categories/tags/parent categories, uploads references, and Rank Math SEO.
    /// </summary>
    private const string Wxr = """
        <?xml version="1.0" encoding="UTF-8"?>
        <rss version="2.0"
          xmlns:excerpt="http://wordpress.org/export/1.2/excerpt/"
          xmlns:content="http://purl.org/rss/1.0/modules/content/"
          xmlns:dc="http://purl.org/dc/elements/1.1/"
          xmlns:wp="http://wordpress.org/export/1.2/">
        <channel>
          <title>Bilgiotu</title>
          <link>https://bilgiotu.com</link>
          <wp:wxr_version>1.2</wp:wxr_version>
          <wp:base_site_url>https://bilgiotu.com</wp:base_site_url>
          <wp:base_link>https://bilgiotu.com</wp:base_link>
          <wp:category>
            <wp:term_id>1</wp:term_id>
            <wp:category_nicename>genel-bilgi</wp:category_nicename>
            <wp:cat_name><![CDATA[Genel Bilgi]]></wp:cat_name>
            <wp:category_parent></wp:category_parent>
          </wp:category>
          <wp:category>
            <wp:term_id>2</wp:term_id>
            <wp:category_nicename>teknoloji</wp:category_nicename>
            <wp:cat_name><![CDATA[Teknoloji]]></wp:cat_name>
            <wp:category_parent></wp:category_parent>
          </wp:category>
          <wp:category>
            <wp:term_id>3</wp:term_id>
            <wp:category_nicename>mobil</wp:category_nicename>
            <wp:cat_name><![CDATA[Mobil]]></wp:cat_name>
            <wp:category_parent>teknoloji</wp:category_parent>
          </wp:category>
          <wp:tag>
            <wp:term_id>11</wp:term_id>
            <wp:tag_slug>bilim</wp:tag_slug>
            <wp:tag_name><![CDATA[bilim]]></wp:tag_name>
          </wp:tag>
          <item>
            <title>Örnek Yazı</title>
            <link>https://bilgiotu.com/ornek-yazi/</link>
            <description><![CDATA[Kısa özet metni]]></description>
            <content:encoded><![CDATA[<p>İçerik &amp; fazlası <img src="https://bilgiotu.com/wp-content/uploads/2020/01/foto.jpg" /> <img src="https://bilgiotu.com/wp-content/uploads/yok.png" /></p>]]></content:encoded>
            <wp:post_id>101</wp:post_id>
            <wp:post_date_gmt>2021-05-06 10:00:00</wp:post_date_gmt>
            <wp:post_modified_gmt>2021-05-07 10:00:00</wp:post_modified_gmt>
            <wp:status>publish</wp:status>
            <wp:post_parent>0</wp:post_parent>
            <wp:post_type>post</wp:post_type>
            <wp:post_name>ornek-yazi</wp:post_name>
            <category domain="category" nicename="genel-bilgi"><![CDATA[Genel Bilgi]]></category>
            <category domain="post_tag" nicename="bilim"><![CDATA[bilim]]></category>
            <wp:postmeta>
              <wp:meta_key>_thumbnail_id</wp:meta_key>
              <wp:meta_value>900</wp:meta_value>
            </wp:postmeta>
            <wp:postmeta>
              <wp:meta_key>rank_math_title</wp:meta_key>
              <wp:meta_value>SEO Başlık</wp:meta_value>
            </wp:postmeta>
            <wp:postmeta>
              <wp:meta_key>rank_math_description</wp:meta_key>
              <wp:meta_value>SEO açıklaması</wp:meta_value>
            </wp:postmeta>
            <wp:postmeta>
              <wp:meta_key>rank_math_robots</wp:meta_key>
              <wp:meta_value>noindex, follow</wp:meta_value>
            </wp:postmeta>
            <wp:postmeta>
              <wp:meta_key>rank_math_og_content_image</wp:meta_key>
              <wp:meta_value>https://bilgiotu.com/wp-content/uploads/2020/01/foto.jpg</wp:meta_value>
            </wp:postmeta>
          </item>
          <item>
            <title>İletişim yazısı</title>
            <link>https://bilgiotu.com/iletisim/</link>
            <content:encoded><![CDATA[<p>Yazı</p>]]></content:encoded>
            <wp:post_id>102</wp:post_id>
            <wp:post_date_gmt>2022-01-01 08:00:00</wp:post_date_gmt>
            <wp:status>publish</wp:status>
            <wp:post_parent>0</wp:post_parent>
            <wp:post_type>post</wp:post_type>
            <wp:post_name>iletisim</wp:post_name>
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
            <wp:postmeta>
              <wp:meta_key><![CDATA[rank_math_description]]></wp:meta_key>
              <wp:meta_value><![CDATA[Sayfa SEO açıklaması]]></wp:meta_value>
            </wp:postmeta>
          </item>
          <item>
            <title>Bekleyen</title>
            <link>https://bilgiotu.com/bekleyen/</link>
            <content:encoded><![CDATA[<p>Bekleyen içerik</p>]]></content:encoded>
            <wp:post_id>103</wp:post_id>
            <wp:post_date_gmt>2023-02-02 09:00:00</wp:post_date_gmt>
            <wp:status>pending</wp:status>
            <wp:post_parent>0</wp:post_parent>
            <wp:post_type>post</wp:post_type>
            <wp:post_name>bekleyen</wp:post_name>
          </item>
          <item>
            <title>Taslak</title>
            <link>https://bilgiotu.com/taslak/</link>
            <content:encoded><![CDATA[<p>Taslak içerik</p>]]></content:encoded>
            <wp:post_id>104</wp:post_id>
            <wp:post_date_gmt>2023-03-03 09:00:00</wp:post_date_gmt>
            <wp:status>draft</wp:status>
            <wp:post_parent>0</wp:post_parent>
            <wp:post_type>post</wp:post_type>
            <wp:post_name>taslak</wp:post_name>
          </item>
          <item>
            <title>Gelecek</title>
            <link>https://bilgiotu.com/gelecek/</link>
            <content:encoded><![CDATA[<p>Zamanlanmış içerik</p>]]></content:encoded>
            <wp:post_id>105</wp:post_id>
            <wp:post_date_gmt>2030-01-01 09:00:00</wp:post_date_gmt>
            <wp:status>future</wp:status>
            <wp:post_parent>0</wp:post_parent>
            <wp:post_type>post</wp:post_type>
            <wp:post_name>gelecek</wp:post_name>
          </item>
          <item>
            <title>Parola korumalı</title>
            <link>https://bilgiotu.com/parola/</link>
            <content:encoded><![CDATA[<p>Gizli</p>]]></content:encoded>
            <wp:post_id>106</wp:post_id>
            <wp:post_date_gmt>2023-04-04 09:00:00</wp:post_date_gmt>
            <wp:status>publish</wp:status>
            <wp:post_password>gizli</wp:post_password>
            <wp:post_parent>0</wp:post_parent>
            <wp:post_type>post</wp:post_type>
            <wp:post_name>parola</wp:post_name>
          </item>
          <item>
            <title>Çöp</title>
            <link>https://bilgiotu.com/cob/</link>
            <content:encoded><![CDATA[<p>Çöp</p>]]></content:encoded>
            <wp:post_id>107</wp:post_id>
            <wp:post_date_gmt>2023-05-05 09:00:00</wp:post_date_gmt>
            <wp:status>trash</wp:status>
            <wp:post_parent>0</wp:post_parent>
            <wp:post_type>post</wp:post_type>
            <wp:post_name>cob</wp:post_name>
          </item>
          <item>
            <title>Rezerve yol</title>
            <link>https://bilgiotu.com/arama/</link>
            <content:encoded><![CDATA[<p>Rezerve</p>]]></content:encoded>
            <wp:post_id>108</wp:post_id>
            <wp:post_date_gmt>2023-06-06 09:00:00</wp:post_date_gmt>
            <wp:status>publish</wp:status>
            <wp:post_parent>0</wp:post_parent>
            <wp:post_type>post</wp:post_type>
            <wp:post_name>arama</wp:post_name>
            <wp:postmeta>
              <wp:meta_key><![CDATA[rank_math_title]]></wp:meta_key>
              <wp:meta_value><![CDATA[Rezerve SEO Başlık]]></wp:meta_value>
            </wp:postmeta>
          </item>
          <item>
            <title>Adsız taslak başlığı</title>
            <link>https://bilgiotu.com/?p=109</link>
            <content:encoded><![CDATA[<p>Boş post_name</p>]]></content:encoded>
            <wp:post_id>109</wp:post_id>
            <wp:post_date_gmt>2023-07-07 09:00:00</wp:post_date_gmt>
            <wp:status>publish</wp:status>
            <wp:post_parent>0</wp:post_parent>
            <wp:post_type>post</wp:post_type>
            <wp:post_name></wp:post_name>
          </item>
          <item>
            <title>Kedi &amp; Köpek</title>
            <link>https://bilgiotu.com/eksik-resim/</link>
            <content:encoded><![CDATA[<p>Kapak eksik</p>]]></content:encoded>
            <wp:post_id>110</wp:post_id>
            <wp:post_date_gmt>2023-08-08 09:00:00</wp:post_date_gmt>
            <wp:status>publish</wp:status>
            <wp:post_parent>0</wp:post_parent>
            <wp:post_type>post</wp:post_type>
            <wp:post_name>eksik-resim</wp:post_name>
            <wp:postmeta>
              <wp:meta_key>_thumbnail_id</wp:meta_key>
              <wp:meta_value>9999</wp:meta_value>
            </wp:postmeta>
          </item>
          <item>
            <title>Örnek Foto</title>
            <link>https://bilgiotu.com/ornek-yazi/foto/</link>
            <wp:post_id>900</wp:post_id>
            <wp:post_date_gmt>2020-01-02 10:00:00</wp:post_date_gmt>
            <wp:status>inherit</wp:status>
            <wp:post_parent>101</wp:post_parent>
            <wp:post_type>attachment</wp:post_type>
            <wp:post_name>foto</wp:post_name>
            <wp:attachment_url>https://bilgiotu.com/wp-content/uploads/2020/01/foto.jpg</wp:attachment_url>
            <wp:postmeta>
              <wp:meta_key>_wp_attached_file</wp:meta_key>
              <wp:meta_value>2020/01/foto.jpg</wp:meta_value>
            </wp:postmeta>
          </item>
          <item>
            <title>Menü öğesi</title>
            <wp:post_id>500</wp:post_id>
            <wp:status>publish</wp:status>
            <wp:post_parent>0</wp:post_parent>
            <wp:post_type>nav_menu_item</wp:post_type>
            <wp:post_name>menu-item</wp:post_name>
          </item>
        </channel>
        </rss>
        """;

    [Fact]
    public async Task UnknownSiteKey_Throws()
    {
        var db = TestData.CreateDb();
        var importer = new WordPressWxrImportService(db);
        await Assert.ThrowsAsync<InvalidOperationException>(() => importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = WriteXml(Wxr),
            SiteKey = TestData.BilgiotuKey,
            DryRun = true
        }));
    }

    [Fact]
    public async Task DryRun_ReportsMappingsAndWritesNothing()
    {
        var fixture = CreateFixture(Wxr);
        var report = await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey,
            DryRun = true
        });

        Assert.True(report.DryRun);
        Assert.Equal(6, report.SourceCounts["post:publish"]);
        Assert.Equal(1, report.SourceCounts["page:publish"]);
        Assert.Equal(1, report.SourceCounts["post:pending"]);
        Assert.Equal(1, report.SourceCounts["post:draft"]);
        Assert.Equal(1, report.SourceCounts["post:future"]);
        Assert.Equal(1, report.SourceCounts["post:trash"]);
        Assert.Equal(1, report.SourceCounts["attachment:inherit"]);
        Assert.Equal(1, report.SkippedTypes["nav_menu_item"]);

        Assert.Equal(10, report.Planned.PostsCreated);
        Assert.Equal(1, report.Planned.PagesCreated);
        Assert.Equal(3, report.Planned.CategoriesCreated);
        Assert.Equal(1, report.Planned.TagsCreated);
        Assert.Equal(1, report.Planned.MediaCreated);

        // Non-public states stay non-public and are listed with their originals.
        Assert.Equal(5, report.NonPublicItems.Count);
        Assert.Equal("Draft", report.NonPublicItems.Single(item => item.WordPressId == 105).TargetStatus);
        Assert.Equal("future", report.NonPublicItems.Single(item => item.WordPressId == 105).OriginalStatus);
        Assert.Equal("Archived", report.NonPublicItems.Single(item => item.WordPressId == 107).TargetStatus);
        Assert.Equal("Draft", report.NonPublicItems.Single(item => item.WordPressId == 106).TargetStatus);

        // URL conflicts: page keeps /iletisim/, post is suffixed; reserved route renamed.
        var collision = Assert.Single(report.UrlConflicts, conflict => conflict.WordPressId == 102);
        Assert.Equal("/iletisim/", collision.OriginalPath);
        Assert.Equal("/iletisim-2/", collision.FinalPath);
        Assert.Equal("self:page:201", collision.OwnerOfOriginal);
        var reserved = Assert.Single(report.UrlConflicts, conflict => conflict.WordPressId == 108);
        Assert.Equal("/arama-wp108/", reserved.FinalPath);

        // Media: no local files → legacy hosting dependency; content reference without attachment.
        Assert.True(report.Media.LegacyHostingDependency);
        Assert.Equal(1, report.Media.AttachmentRecords);
        Assert.Equal(1, report.Media.FilesMissingLocally);
        Assert.Equal(2, report.Media.ContentUploadPathsReferenced);
        Assert.Equal(1, report.Media.ContentUploadPathsUnresolved);
        Assert.Contains("yok.png", report.Media.UnresolvedContentSamples.Single());

        // SEO counts.
        Assert.Equal(2, report.Seo.TitlesMapped);
        Assert.Equal(2, report.Seo.DescriptionsMapped);
        Assert.Equal(1, report.Seo.RobotsMapped);
        Assert.Equal(1, report.Seo.OgImagesMapped);

        // Nothing was persisted — dry runs are pure.
        Assert.False(fixture.Db.Posts.Any());
        Assert.False(fixture.Db.Pages.Any());
        Assert.False(fixture.Db.MediaFiles.Any());
        Assert.False(fixture.Db.Categories.Any());
        Assert.False(fixture.Db.Tags.Any());
        Assert.False(fixture.Db.Languages.Any());
        Assert.False(fixture.Db.SeoMetadata.Any());
    }

    [Fact]
    public async Task RealImport_MapsStatusesFieldsMediaAndSeo()
    {
        var fixture = CreateFixture(Wxr);
        var report = await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey
        });

        Assert.Equal(10, report.Written.PostsCreated);
        Assert.Equal(1, report.Written.PagesCreated);

        var post101 = fixture.Db.Posts.Single(post => post.WordPressId == 101);
        Assert.Equal(PostStatus.Published, post101.Status);
        Assert.Equal("ornek-yazi", post101.Slug);
        Assert.Equal("Örnek Yazı", post101.TitleTr);
        Assert.Equal("Kısa özet metni", post101.SubtitleTr);
        Assert.Contains("wp-content/uploads/yok.png", post101.ContentTr);
        Assert.Equal(new DateTimeOffset(2021, 5, 6, 10, 0, 0, TimeSpan.Zero), post101.PublishedAt);
        Assert.Equal("genel-bilgi", Assert.Single(post101.Categories).Category.Slug);
        Assert.Equal("bilim", Assert.Single(post101.Tags).Tag.Slug);

        var media = fixture.Db.MediaFiles.Single();
        Assert.Equal("https://bilgiotu.com/wp-content/uploads/2020/01/foto.jpg", media.PublicUrl);
        Assert.Equal("image/jpeg", media.ContentType);
        Assert.Equal(media.Id, post101.FeaturedImageId);

        // Titles are HTML-decoded; the "&" title proves it.
        Assert.Equal("Kedi & Köpek", fixture.Db.Posts.Single(post => post.WordPressId == 110).TitleTr);

        // Status mapping.
        Assert.Equal(PostStatus.Draft, fixture.Db.Posts.Single(p => p.WordPressId == 103).Status);
        Assert.Equal(PostStatus.Draft, fixture.Db.Posts.Single(p => p.WordPressId == 104).Status);
        Assert.Equal(PostStatus.Draft, fixture.Db.Posts.Single(p => p.WordPressId == 105).Status);
        Assert.Equal(PostStatus.Draft, fixture.Db.Posts.Single(p => p.WordPressId == 106).Status);
        Assert.Equal(PostStatus.Archived, fixture.Db.Posts.Single(p => p.WordPressId == 107).Status);

        // Import must never create Scheduled rows (the publisher job would publish them).
        Assert.DoesNotContain(fixture.Db.Posts, post => post.Status == PostStatus.Scheduled);

        // Slug collision + reserved route + empty post_name fallback.
        Assert.Equal("iletisim", fixture.Db.Pages.Single(page => page.WordPressId == 201).Slug);
        Assert.Equal("iletisim-2", fixture.Db.Posts.Single(post => post.WordPressId == 102).Slug);
        Assert.Equal("arama-wp108", fixture.Db.Posts.Single(post => post.WordPressId == 108).Slug);
        Assert.Equal("post-109", fixture.Db.Posts.Single(post => post.WordPressId == 109).Slug);

        // Broken thumbnail is reported, not invented.
        Assert.Equal(1, report.Media.BrokenFeaturedReferences);
        Assert.Null(fixture.Db.Posts.Single(post => post.WordPressId == 110).FeaturedImageId);

        // SEO rows bound to the real database ids of their entities.
        var seo101 = fixture.Db.SeoMetadata.Single(s => s.EntityType == "post" && s.EntityId == post101.Id);
        Assert.Equal("SEO Başlık", seo101.Title);
        Assert.Equal("SEO açıklaması", seo101.Description);
        Assert.Equal("noindex,follow", seo101.Robots);
        Assert.Equal(media.Id, seo101.ImageMediaFileId);

        var post108 = fixture.Db.Posts.Single(post => post.WordPressId == 108);
        var seo108 = fixture.Db.SeoMetadata.Single(s => s.EntityType == "post" && s.EntityId == post108.Id);
        Assert.Equal("Rezerve SEO Başlık", seo108.Title);
        Assert.Equal(2, fixture.Db.SeoMetadata.Count(s => s.EntityType == "post"));

        var page201 = fixture.Db.Pages.Single(page => page.WordPressId == 201);
        var seo201 = fixture.Db.SeoMetadata.Single(s => s.EntityType == "page" && s.EntityId == page201.Id);
        Assert.Equal("Sayfa SEO açıklaması", seo201.Description);
        Assert.All(fixture.Db.SeoMetadata, seo => Assert.True(seo.EntityId > 0));

        // Category parents resolved.
        var mobil = fixture.Db.Categories.Single(category => category.Slug == "mobil");
        var teknoloji = fixture.Db.Categories.Single(category => category.Slug == "teknoloji");
        Assert.Equal(teknoloji.Id, mobil.ParentId);
    }

    [Fact]
    public async Task RealImport_KeepsNonPublicItemsOutOfPublicReads()
    {
        var fixture = CreateFixture(Wxr);
        await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey
        });

        var (websites, _, posts, pages) = TestData.CreateServices(fixture.Db);
        var service = new PublicSiteService(fixture.Db, websites, posts, pages);

        foreach (var item in new[] { "bekleyen", "taslak", "gelecek", "parola", "cob" })
        {
            Assert.Null(await service.FindPostBySlugAsync(fixture.Website.Id, item));
        }

        var visible = await (await service.PostsQueryAsync(fixture.Website.Id)).ToListAsync();
        Assert.All(visible, post => Assert.Equal(PostStatus.Published, post.Status));
        Assert.DoesNotContain(visible, post => post.Slug is "bekleyen" or "taslak" or "gelecek" or "parola" or "cob");
    }

    [Fact]
    public async Task SecondImport_IsRepeatable_WithoutDuplicatesOrDoubleSuffixes()
    {
        var fixture = CreateFixture(Wxr);
        var first = await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey
        });
        var second = await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey
        });

        Assert.Equal(0, second.Written.PostsCreated);
        Assert.Equal(0, second.Written.PagesCreated);
        Assert.Equal(0, second.Written.MediaCreated);
        Assert.Equal(first.Written.PostsCreated, second.Written.PostsUpdated);
        Assert.Equal(1, second.Written.PagesUpdated);

        Assert.Equal(10, fixture.Db.Posts.Count());
        Assert.Equal(1, fixture.Db.Pages.Count());
        Assert.Equal(1, fixture.Db.MediaFiles.Count());
        Assert.Equal(3, fixture.Db.Categories.Count());
        Assert.Equal(1, fixture.Db.Tags.Count());
        Assert.Single(fixture.Db.Languages);
        Assert.Equal(3, fixture.Db.SeoMetadata.Count());
        Assert.Equal(3, second.Written.SeoUpdated);
        Assert.Equal(0, second.Written.SeoCreated);

        // Re-importing must not duplicate taxonomy link rows.
        Assert.Equal(1, fixture.Db.Set<PostCategoryEntity>().Count());
        Assert.Equal(1, fixture.Db.Set<PostTagEntity>().Count());

        // Stored slugs survive re-runs: no "-3", no re-suffixing.
        Assert.Equal("iletisim-2", fixture.Db.Posts.Single(post => post.WordPressId == 102).Slug);
        Assert.Equal("arama-wp108", fixture.Db.Posts.Single(post => post.WordPressId == 108).Slug);
        Assert.Equal("iletisim", fixture.Db.Pages.Single(page => page.WordPressId == 201).Slug);
        Assert.Empty(second.UrlConflicts);
    }

    [Fact]
    public async Task Import_NeverOverwritesUnrelatedRecordsOwningASlug()
    {
        var fixture = CreateFixture(Wxr);
        var manual = TestData.AddPost(fixture.Db, fixture.Website.Id, "ornek-yazi", titleTr: "Manuel yazı");
        manual.ContentTr = "dokunulmaz";
        fixture.Db.SaveChanges();

        await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey
        });

        var untouched = fixture.Db.Posts.Single(post => post.Id == manual.Id);
        Assert.Equal("Manuel yazı", untouched.TitleTr);
        Assert.Equal("dokunulmaz", untouched.ContentTr);

        var imported = fixture.Db.Posts.Single(post => post.WordPressId == 101);
        Assert.Equal("ornek-yazi-2", imported.Slug);
    }

    [Fact]
    public async Task Import_CopiesLocalUploads_WhenSourceAndTargetAreProvided()
    {
        var fixture = CreateFixture(Wxr);
        var uploadsDir = TempDir();
        var mediaTarget = TempDir();
        _tempPaths.Add(uploadsDir);
        _tempPaths.Add(mediaTarget);

        Directory.CreateDirectory(Path.Combine(uploadsDir, "2020", "01"));
        File.WriteAllText(Path.Combine(uploadsDir, "2020", "01", "foto.jpg"), "jpeg-bytes");

        var report = await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey,
            UploadsSourceDir = uploadsDir,
            MediaTargetDir = mediaTarget
        });

        Assert.Equal(1, report.Media.FilesFoundLocally);
        Assert.Equal(0, report.Media.FilesMissingLocally);
        Assert.False(report.Media.LegacyHostingDependency);

        var copied = Path.Combine(mediaTarget, TestData.BilgiotuKey, "2020", "01", "foto.jpg");
        Assert.True(File.Exists(copied));

        var media = fixture.Db.MediaFiles.Single();
        Assert.Equal("/uploads/bilgiotu/2020/01/foto.jpg", media.PublicUrl);
        Assert.Equal(10, media.Size);
    }

    [Fact]
    public void Parser_SupportsLegacyCategoryAndTagIdElements()
    {
        const string legacy = """
            <?xml version="1.0" encoding="UTF-8"?>
            <rss version="2.0" xmlns:wp="http://wordpress.org/export/1.2/">
            <channel>
              <wp:base_site_url>https://bilgiotu.com</wp:base_site_url>
              <wp:base_link>https://bilgiotu.com</wp:base_link>
              <wp:category>
                <wp:category_id>7</wp:category_id>
                <wp:category_nicename>eski-kategori</wp:category_nicename>
                <wp:cat_name><![CDATA[Eski Kategori]]></wp:cat_name>
              </wp:category>
              <wp:tag>
                <wp:tag_id>8</wp:tag_id>
                <wp:tag_slug>eski-etiket</wp:tag_slug>
                <wp:tag_name><![CDATA[eski-etiket]]></wp:tag_name>
              </wp:tag>
            </channel>
            </rss>
            """;

        var doc = WordPressWxrParser.Parse(WriteXml(legacy));
        Assert.Equal(7, Assert.Single(doc.Categories).TermId);
        Assert.Equal(8, Assert.Single(doc.Tags).TermId);
    }

    [Fact]
    public async Task Import_TermIdsArePersistedSoReimportMatchesByWordPresId()
    {
        var fixture = CreateFixture(Wxr);
        await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey
        });

        Assert.Equal(1, fixture.Db.Categories.Single(c => c.Slug == "genel-bilgi").WordPressId);
        Assert.Equal(2, fixture.Db.Categories.Single(c => c.Slug == "teknoloji").WordPressId);
        Assert.Equal(3, fixture.Db.Categories.Single(c => c.Slug == "mobil").WordPressId);
        Assert.Equal(11, fixture.Db.Tags.Single(t => t.Slug == "bilim").WordPressId);
        Assert.Equal(900, fixture.Db.MediaFiles.Single().WordPressId);
    }

    [Fact]
    public async Task DryRun_WithExistingSiteLanguage_DoesNotPlanLanguageCreation()
    {
        var fixture = CreateFixture(Wxr);
        TestData.AddLanguage(fixture.Db, "tr");
        var report = await fixture.Importer.RunAsync(new WordPressWxrImportOptions
        {
            XmlPath = fixture.XmlPath,
            SiteKey = TestData.BilgiotuKey,
            DryRun = true
        });

        Assert.Equal(0, report.Planned.LanguagesCreated);
        Assert.DoesNotContain(report.Warnings, warning => warning.Contains("Language", StringComparison.Ordinal));
    }

    [Fact]
    public void Parser_ReadsTermsItemsAndMeta()
    {
        var path = WriteXml(Wxr);
        var doc = WordPressWxrParser.Parse(path);

        Assert.Equal("https://bilgiotu.com", doc.BaseSiteUrl);
        Assert.Equal(3, doc.Categories.Count);
        Assert.Equal(1, doc.Categories.Single(c => c.Slug == "genel-bilgi").TermId);
        Assert.Equal(3, doc.Categories.Single(c => c.Slug == "mobil").TermId);
        Assert.Equal("teknoloji", doc.Categories.Single(c => c.Slug == "mobil").ParentSlug);
        Assert.Single(doc.Tags);
        Assert.Equal(11, doc.Tags.Single().TermId);

        var item = doc.Items.Single(i => i.WordPressId == 101);
        Assert.Equal("post", item.PostType);
        Assert.Equal("publish", item.Status);
        Assert.Equal(["genel-bilgi"], item.CategorySlugs);
        Assert.Equal(["bilim"], item.TagSlugs);
        Assert.Equal("900", item.MetaValue("_thumbnail_id"));
        Assert.Equal(new DateTimeOffset(2021, 5, 6, 10, 0, 0, TimeSpan.Zero), item.PublishedAtUtc);

        var password = doc.Items.Single(i => i.WordPressId == 106);
        Assert.Equal("gizli", password.Password);

        var attachment = doc.Items.Single(i => i.WordPressId == 900);
        Assert.Equal("https://bilgiotu.com/wp-content/uploads/2020/01/foto.jpg", attachment.AttachmentUrl);
    }
}
