using System.Security.Claims;
using AutoPress.Models.Comments;
using AutoPress.Models.Posts;
using AutoPress.Services;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Tests;

/// <summary>
/// Shared fixtures: each test gets its own in-memory database so tests stay isolated.
/// </summary>
internal static class TestData
{
    public const string EskiPanoKey = "eskipano";
    public const string BilgiotuKey = "bilgiotu";

    public static AppDbContext CreateDb()
        => new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"autopress-tests-{Guid.NewGuid()}")
            .Options);

    public static WebsiteEntity AddWebsite(
        AppDbContext db,
        string slug,
        bool isActive = true,
        bool isDefault = false)
    {
        var website = new WebsiteEntity
        {
            Name = slug,
            Slug = slug,
            Domain = $"{slug}.test",
            DefaultLanguageCode = "tr",
            IsActive = isActive,
            IsDefault = isDefault,
            CreatedAt = new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero)
        };
        db.Websites.Add(website);
        db.SaveChanges();
        return website;
    }

    public static PostEntity AddPost(
        AppDbContext db,
        long websiteId,
        string slug,
        PostStatus status = PostStatus.Published,
        DateTimeOffset? publishedAt = null,
        string? titleTr = null,
        string postType = "post",
        long? wordPressId = null)
    {
        var post = new PostEntity
        {
            WebsiteId = websiteId,
            PostType = postType,
            Slug = slug,
            Status = status,
            TitleTr = titleTr ?? slug,
            PublishedAt = publishedAt ?? (status == PostStatus.Draft ? null : new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero)),
            CreatedAt = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero)
        };
        db.Posts.Add(post);
        db.SaveChanges();
        return post;
    }

    public static PageEntity AddPage(
        AppDbContext db,
        long websiteId,
        string slug,
        PostStatus status = PostStatus.Published,
        string? titleTr = null,
        long? wordPressId = null)
    {
        var page = new PageEntity
        {
            WebsiteId = websiteId,
            Slug = slug,
            Status = status,
            TitleTr = titleTr ?? slug,
            PublishedAt = status == PostStatus.Published ? new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero) : null,
            CreatedAt = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero),
            WordPressId = wordPressId
        };
        db.Pages.Add(page);
        db.SaveChanges();
        return page;
    }

    public static CategoryEntity AddCategory(AppDbContext db, long websiteId, string slug, long? wordPressId = null)
    {
        var category = new CategoryEntity
        {
            WebsiteId = websiteId,
            Slug = slug,
            TitleTr = slug,
            WordPressId = wordPressId
        };
        db.Categories.Add(category);
        db.SaveChanges();
        return category;
    }

    public static TagEntity AddTag(AppDbContext db, long websiteId, string slug, long? wordPressId = null)
    {
        var tag = new TagEntity
        {
            WebsiteId = websiteId,
            Slug = slug,
            Name = slug,
            WordPressId = wordPressId
        };
        db.Tags.Add(tag);
        db.SaveChanges();
        return tag;
    }

    public static void LinkCategory(AppDbContext db, long postId, long categoryId)
    {
        db.Set<PostCategoryEntity>().Add(new PostCategoryEntity { PostId = postId, CategoryId = categoryId });
        db.SaveChanges();
    }

    public static void LinkTag(AppDbContext db, long postId, long tagId)
    {
        db.Set<PostTagEntity>().Add(new PostTagEntity { PostId = postId, TagId = tagId });
        db.SaveChanges();
    }

    public static LanguageEntity AddLanguage(AppDbContext db, string code)
    {
        var language = new LanguageEntity
        {
            LanguageCode = code,
            Name = code,
            LanguageName = code,
            Enabled = true,
            Priority = 1,
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.Languages.Add(language);
        db.SaveChanges();
        return language;
    }

    public static CommentEntity AddComment(
        AppDbContext db,
        long websiteId,
        long postId,
        long? wordPressId,
        CommentStatus status = CommentStatus.Approved,
        string commentType = "comment",
        string authorName = "Yorumcu",
        string content = "Yorum metni",
        long? parentCommentId = null,
        DateTimeOffset? createdAt = null)
    {
        var comment = new CommentEntity
        {
            WebsiteId = websiteId,
            PostId = postId,
            WordPressId = wordPressId,
            Status = status,
            CommentType = commentType,
            AuthorName = authorName,
            Content = content,
            ParentCommentId = parentCommentId,
            CreatedAt = createdAt ?? new DateTimeOffset(2024, 1, 2, 0, 0, 0, TimeSpan.Zero)
        };
        db.Comments.Add(comment);
        db.SaveChanges();
        return comment;
    }

    public static ClaimsPrincipal AdminPrincipal()
        => new(new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "admin@test"), new Claim(ClaimTypes.Role, "Admin")],
            authenticationType: "Test"));

    public static ClaimsPrincipal AnonymousPrincipal()
        => new(new ClaimsIdentity());

    public static void AttachContext(ControllerBase controller, ClaimsPrincipal? user = null)
        => controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user ?? AnonymousPrincipal() }
        };

    public static (WebsiteService Websites, SeoMetadataService Seo, PostService Posts, PageService Pages) CreateServices(AppDbContext db)
    {
        var websites = new WebsiteService(db);
        var seo = new SeoMetadataService(db, websites);
        return (websites, seo, new PostService(db, websites, seo), new PageService(db, websites, seo));
    }
}
