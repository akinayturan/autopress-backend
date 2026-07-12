using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Storage;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<PostEntity> Posts => Set<PostEntity>();
    public DbSet<PageEntity> Pages => Set<PageEntity>();
    public DbSet<MediaFileEntity> MediaFiles => Set<MediaFileEntity>();
    public DbSet<CategoryEntity> Categories => Set<CategoryEntity>();
    public DbSet<TagEntity> Tags => Set<TagEntity>();
    public DbSet<ContentPromptEntity> ContentPrompts => Set<ContentPromptEntity>();
    public DbSet<PromptPostEntity> PromptPosts => Set<PromptPostEntity>();
    public DbSet<SocialPublicationEntity> SocialPublications => Set<SocialPublicationEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PostEntity>(post =>
        {
            post.ToTable("posts");
            post.HasIndex(x => x.Slug).IsUnique();
            post.HasIndex(x => x.WordPressId).IsUnique();
            post.Property(x => x.PostType).HasMaxLength(32);
            post.Property(x => x.Title).HasMaxLength(1_000);
            post.Property(x => x.TitleTr).HasMaxLength(1_000);
            post.Property(x => x.TitleEn).HasMaxLength(1_000);
            post.Property(x => x.TitlePt).HasMaxLength(1_000);
            post.Property(x => x.SubtitleTr).HasMaxLength(1_000);
            post.Property(x => x.SubtitleEn).HasMaxLength(1_000);
            post.Property(x => x.SubtitlePt).HasMaxLength(1_000);
            post.Property(x => x.Slug).HasMaxLength(300);
            post.Property(x => x.Excerpt).HasMaxLength(500);
            post.Property(x => x.SeoTitle).HasMaxLength(300);
            post.Property(x => x.SeoDescription).HasMaxLength(500);
            post.Property(x => x.CanonicalUrl).HasMaxLength(2_000);
            post.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            post.HasOne(x => x.FeaturedImage)
                .WithMany()
                .HasForeignKey(x => x.FeaturedImageId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PageEntity>(page =>
        {
            page.ToTable("pages");
            page.HasIndex(x => x.Slug).IsUnique();
            page.HasIndex(x => x.WordPressId).IsUnique();
            page.Property(x => x.Title).HasMaxLength(1_000);
            page.Property(x => x.TitleTr).HasMaxLength(1_000);
            page.Property(x => x.TitleEn).HasMaxLength(1_000);
            page.Property(x => x.TitlePt).HasMaxLength(1_000);
            page.Property(x => x.Slug).HasMaxLength(300);
            page.Property(x => x.Excerpt).HasMaxLength(500);
            page.Property(x => x.SeoTitle).HasMaxLength(300);
            page.Property(x => x.SeoDescription).HasMaxLength(500);
            page.Property(x => x.CanonicalUrl).HasMaxLength(2_000);
            page.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            page.HasOne(x => x.FeaturedImage)
                .WithMany()
                .HasForeignKey(x => x.FeaturedImageId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<MediaFileEntity>(file =>
        {
            file.ToTable("media_files");
            file.HasIndex(x => x.StoragePath).IsUnique();
            file.HasIndex(x => x.WordPressId).IsUnique();
            file.Property(x => x.FileName).HasMaxLength(255);
            file.Property(x => x.StoragePath).HasMaxLength(1_000);
            file.Property(x => x.PublicUrl).HasMaxLength(2_000);
            file.Property(x => x.ContentType).HasMaxLength(255);
            file.Property(x => x.AltText).HasMaxLength(500);
        });

        modelBuilder.Entity<CategoryEntity>(category =>
        {
            category.ToTable("categories");
            category.HasIndex(x => x.Slug).IsUnique();
            category.HasIndex(x => x.WordPressId).IsUnique();
            category.Property(x => x.Name).HasMaxLength(255);
            category.Property(x => x.Slug).HasMaxLength(255);
            category.Property(x => x.Description).HasMaxLength(1_000);
            category.HasOne(x => x.Parent)
                .WithMany()
                .HasForeignKey(x => x.ParentId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<TagEntity>(tag =>
        {
            tag.ToTable("tags");
            tag.HasIndex(x => x.Slug).IsUnique();
            tag.HasIndex(x => x.WordPressId).IsUnique();
            tag.Property(x => x.Name).HasMaxLength(255);
            tag.Property(x => x.Slug).HasMaxLength(255);
            tag.Property(x => x.Description).HasMaxLength(1_000);
        });

        modelBuilder.Entity<PostCategoryEntity>(postCategory =>
        {
            postCategory.ToTable("post_categories");
            postCategory.HasKey(x => new { x.PostId, x.CategoryId });
            postCategory.HasOne(x => x.Post)
                .WithMany(x => x.Categories)
                .HasForeignKey(x => x.PostId)
                .OnDelete(DeleteBehavior.Cascade);
            postCategory.HasOne(x => x.Category)
                .WithMany(x => x.Posts)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PostTagEntity>(postTag =>
        {
            postTag.ToTable("post_tags");
            postTag.HasKey(x => new { x.PostId, x.TagId });
            postTag.HasOne(x => x.Post)
                .WithMany(x => x.Tags)
                .HasForeignKey(x => x.PostId)
                .OnDelete(DeleteBehavior.Cascade);
            postTag.HasOne(x => x.Tag)
                .WithMany(x => x.Posts)
                .HasForeignKey(x => x.TagId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ContentPromptEntity>(contentPrompt =>
        {
            contentPrompt.ToTable("content_prompts");
            contentPrompt.HasIndex(x => new { x.PromptDate, x.PromptOrder }).IsUnique();
            contentPrompt.HasIndex(x => x.PromptFilePath).IsUnique();
            contentPrompt.Property(x => x.TopicTitle).HasMaxLength(1_000);
            contentPrompt.Property(x => x.PromptFilePath).HasMaxLength(1_000);
            contentPrompt.Property(x => x.ArticleFilePath).HasMaxLength(1_000);
            contentPrompt.Property(x => x.ImageFilePath).HasMaxLength(1_000);
            contentPrompt.Property(x => x.Status).HasMaxLength(32);
            contentPrompt.HasOne(x => x.Category)
                .WithMany()
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
            contentPrompt.HasOne(x => x.MediaFile)
                .WithMany()
                .HasForeignKey(x => x.MediaFileId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PromptPostEntity>(promptPost =>
        {
            promptPost.ToTable("prompt_posts");
            promptPost.HasIndex(x => x.ContentPromptId).IsUnique();
            promptPost.Property(x => x.Slug).HasMaxLength(300);
            promptPost.Property(x => x.PostUrl).HasMaxLength(2_000);
            promptPost.Property(x => x.PublishResult).HasMaxLength(1_000);
            promptPost.HasOne(x => x.ContentPrompt)
                .WithOne(x => x.PromptPost)
                .HasForeignKey<PromptPostEntity>(x => x.ContentPromptId)
                .OnDelete(DeleteBehavior.Cascade);
            promptPost.HasOne(x => x.Post)
                .WithMany()
                .HasForeignKey(x => x.PostId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<SocialPublicationEntity>(socialPublication =>
        {
            socialPublication.ToTable("social_publications");
            socialPublication.HasIndex(x => new { x.ContentPromptId, x.Platform }).IsUnique();
            socialPublication.Property(x => x.Platform).HasMaxLength(64);
            socialPublication.Property(x => x.Title).HasMaxLength(500);
            socialPublication.Property(x => x.Description).HasMaxLength(1_000);
            socialPublication.Property(x => x.AltText).HasMaxLength(500);
            socialPublication.Property(x => x.Hashtags).HasMaxLength(1_000);
            socialPublication.Property(x => x.BoardId).HasMaxLength(255);
            socialPublication.Property(x => x.BoardSectionId).HasMaxLength(255);
            socialPublication.Property(x => x.ExternalId).HasMaxLength(255);
            socialPublication.Property(x => x.ExternalUrl).HasMaxLength(2_000);
            socialPublication.Property(x => x.SocialLink).HasMaxLength(2_000);
            socialPublication.Property(x => x.PublishResult).HasMaxLength(1_000);
            socialPublication.HasOne(x => x.ContentPrompt)
                .WithMany(x => x.SocialPublications)
                .HasForeignKey(x => x.ContentPromptId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
