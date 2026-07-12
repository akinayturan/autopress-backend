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
    }
}
