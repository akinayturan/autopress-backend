using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Storage;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<WebsiteEntity> Websites => Set<WebsiteEntity>();
    public DbSet<SeoMetadataEntity> SeoMetadata => Set<SeoMetadataEntity>();
    public DbSet<PostEntity> Posts => Set<PostEntity>();
    public DbSet<PageEntity> Pages => Set<PageEntity>();
    public DbSet<MediaFileEntity> MediaFiles => Set<MediaFileEntity>();
    public DbSet<CategoryEntity> Categories => Set<CategoryEntity>();
    public DbSet<TagEntity> Tags => Set<TagEntity>();
    public DbSet<CommentEntity> Comments => Set<CommentEntity>();
    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<TokenEntity> Tokens => Set<TokenEntity>();
    public DbSet<LanguageEntity> Languages => Set<LanguageEntity>();
    public DbSet<LanguageKeyEntity> LanguageKeys => Set<LanguageKeyEntity>();
    public DbSet<LanguageValueEntity> LanguageValues => Set<LanguageValueEntity>();
    public DbSet<PromptEntity> Prompts => Set<PromptEntity>();
    public DbSet<PromptInputEntity> PromptInputs => Set<PromptInputEntity>();
    public DbSet<PromptCronRunEntity> PromptCronRuns => Set<PromptCronRunEntity>();
    public DbSet<PromptPostEntity> PromptPosts => Set<PromptPostEntity>();
    public DbSet<SocialPublicationEntity> SocialPublications => Set<SocialPublicationEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PromptCronRunEntity>(run =>
        {
            run.ToTable("prompt_cron_runs");
            run.HasIndex(x => new { x.WebsiteId, x.PromptInputId }).IsUnique();
            run.HasIndex(x => x.WebsiteId).IsUnique().HasFilter("\"Status\" IN ('Queued', 'Running')");
            run.HasIndex(x => new { x.Status, x.AvailableAt });
            run.Property(x => x.Status).HasMaxLength(24);
            run.Property(x => x.Stage).HasMaxLength(24);
            run.Property(x => x.Error).HasMaxLength(500);
            run.Property(x => x.PostUrl).HasMaxLength(2_000);
            run.Property(x => x.CoverType).HasMaxLength(32);
            run.HasOne(x => x.PromptInput).WithMany().HasForeignKey(x => x.PromptInputId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WebsiteEntity>(website =>
        {
            website.ToTable("websites");
            website.HasIndex(x => x.Slug).IsUnique();
            website.HasIndex(x => x.Domain).IsUnique();
            website.HasIndex(x => x.IsDefault).HasFilter("\"IsDefault\" = TRUE").IsUnique();
            website.Property(x => x.Name).HasMaxLength(255);
            website.Property(x => x.Slug).HasMaxLength(128);
            website.Property(x => x.Domain).HasMaxLength(255);
            website.Property(x => x.DefaultLanguageCode).HasMaxLength(16);
            website.Property(x => x.GoogleAnalyticsId).HasMaxLength(128);
            website.Property(x => x.GoogleSiteVerification).HasMaxLength(255);
            website.Property(x => x.YandexVerification).HasMaxLength(255);
            website.HasOne(x => x.LogoMediaFile)
                .WithMany()
                .HasForeignKey(x => x.LogoMediaFileId)
                .OnDelete(DeleteBehavior.SetNull);
            website.HasOne(x => x.DefaultSocialImageMediaFile)
                .WithMany()
                .HasForeignKey(x => x.DefaultSocialImageMediaFileId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<SeoMetadataEntity>(metadata =>
        {
            metadata.ToTable("seo_metadata");
            metadata.HasIndex(x => new { x.WebsiteId, x.EntityType, x.EntityId, x.LanguageId }).IsUnique();
            metadata.Property(x => x.EntityType).HasMaxLength(32);
            metadata.Property(x => x.Title).HasMaxLength(300);
            metadata.Property(x => x.Description).HasMaxLength(500);
            metadata.Property(x => x.CanonicalPath).HasMaxLength(2_000);
            metadata.Property(x => x.Robots).HasMaxLength(128);
            metadata.HasOne(x => x.Website)
                .WithMany()
                .HasForeignKey(x => x.WebsiteId)
                .OnDelete(DeleteBehavior.Cascade);
            metadata.HasOne(x => x.ImageMediaFile)
                .WithMany()
                .HasForeignKey(x => x.ImageMediaFileId)
                .OnDelete(DeleteBehavior.SetNull);
            metadata.HasOne(x => x.Language)
                .WithMany()
                .HasForeignKey(x => x.LanguageId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PostEntity>(post =>
        {
            post.ToTable("posts");
            post.HasIndex(x => new { x.WebsiteId, x.Slug }).IsUnique();
            post.HasIndex(x => new { x.WebsiteId, x.WordPressId }).IsUnique();
            post.Property(x => x.PostType).HasMaxLength(32);
            post.Property(x => x.TitleTr).HasMaxLength(1_000);
            post.Property(x => x.TitleEn).HasMaxLength(1_000);
            post.Property(x => x.TitlePt).HasMaxLength(1_000);
            post.Property(x => x.SubtitleTr).HasMaxLength(1_000);
            post.Property(x => x.SubtitleEn).HasMaxLength(1_000);
            post.Property(x => x.SubtitlePt).HasMaxLength(1_000);
            post.Property(x => x.Slug).HasMaxLength(300);
            post.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            post.HasOne(x => x.FeaturedImage)
                .WithMany()
                .HasForeignKey(x => x.FeaturedImageId)
                .OnDelete(DeleteBehavior.SetNull);
            post.HasOne(x => x.Website)
                .WithMany()
                .HasForeignKey(x => x.WebsiteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PageEntity>(page =>
        {
            page.ToTable("pages");
            page.HasIndex(x => new { x.WebsiteId, x.Slug }).IsUnique();
            page.HasIndex(x => new { x.WebsiteId, x.WordPressId }).IsUnique();
            page.Property(x => x.TitleTr).HasMaxLength(1_000);
            page.Property(x => x.TitleEn).HasMaxLength(1_000);
            page.Property(x => x.TitlePt).HasMaxLength(1_000);
            page.Property(x => x.Slug).HasMaxLength(300);
            page.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            page.HasOne(x => x.FeaturedImage)
                .WithMany()
                .HasForeignKey(x => x.FeaturedImageId)
                .OnDelete(DeleteBehavior.SetNull);
            page.HasOne(x => x.Website)
                .WithMany()
                .HasForeignKey(x => x.WebsiteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MediaFileEntity>(file =>
        {
            file.ToTable("media_files");
            file.HasIndex(x => x.StoragePath).IsUnique();
            file.HasIndex(x => new { x.WebsiteId, x.WordPressId }).IsUnique();
            file.Property(x => x.FileName).HasMaxLength(255);
            file.Property(x => x.StoragePath).HasMaxLength(1_000);
            file.Property(x => x.PublicUrl).HasMaxLength(2_000);
            file.Property(x => x.ContentType).HasMaxLength(255);
            file.Property(x => x.AltText).HasMaxLength(500);
            file.HasOne(x => x.Website)
                .WithMany()
                .HasForeignKey(x => x.WebsiteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CategoryEntity>(category =>
        {
            category.ToTable("categories");
            category.HasIndex(x => new { x.WebsiteId, x.Slug }).IsUnique();
            category.HasIndex(x => new { x.WebsiteId, x.WordPressId }).IsUnique();
            category.Property(x => x.TitleTr).HasMaxLength(255);
            category.Property(x => x.TitleEn).HasMaxLength(255);
            category.Property(x => x.TitlePt).HasMaxLength(255);
            category.Property(x => x.Slug).HasMaxLength(255);
            category.Property(x => x.ContentTr).HasMaxLength(1_000);
            category.Property(x => x.ContentEn).HasMaxLength(1_000);
            category.Property(x => x.ContentPt).HasMaxLength(1_000);
            category.HasOne(x => x.Parent)
                .WithMany()
                .HasForeignKey(x => x.ParentId)
                .OnDelete(DeleteBehavior.SetNull);
            category.HasOne(x => x.FeaturedImage)
                .WithMany()
                .HasForeignKey(x => x.FeaturedImageId)
                .OnDelete(DeleteBehavior.SetNull);
            category.HasOne(x => x.Website)
                .WithMany()
                .HasForeignKey(x => x.WebsiteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TagEntity>(tag =>
        {
            tag.ToTable("tags");
            tag.HasIndex(x => new { x.WebsiteId, x.Slug }).IsUnique();
            tag.HasIndex(x => new { x.WebsiteId, x.WordPressId }).IsUnique();
            tag.Property(x => x.Name).HasMaxLength(255);
            tag.Property(x => x.Slug).HasMaxLength(255);
            tag.Property(x => x.Description).HasMaxLength(1_000);
            tag.HasOne(x => x.Website)
                .WithMany()
                .HasForeignKey(x => x.WebsiteId)
                .OnDelete(DeleteBehavior.Restrict);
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

        modelBuilder.Entity<CommentEntity>(comment =>
        {
            comment.ToTable("comments");
            comment.HasIndex(x => new { x.WebsiteId, x.WordPressId }).IsUnique();
            comment.HasIndex(x => new { x.PostId, x.Status });
            comment.Property(x => x.AuthorName).HasMaxLength(255);
            comment.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            comment.Property(x => x.WordPressStatus).HasMaxLength(64);
            comment.Property(x => x.CommentType).HasMaxLength(32);
            comment.HasOne(x => x.Website)
                .WithMany()
                .HasForeignKey(x => x.WebsiteId)
                .OnDelete(DeleteBehavior.Cascade);
            comment.HasOne(x => x.Post)
                .WithMany()
                .HasForeignKey(x => x.PostId)
                .OnDelete(DeleteBehavior.Cascade);
            comment.HasOne(x => x.ParentComment)
                .WithMany(x => x.Replies)
                .HasForeignKey(x => x.ParentCommentId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<UserEntity>(user =>
        {
            user.ToTable("users");
            user.HasIndex(x => x.Email).IsUnique();
            user.Property(x => x.FirstName).HasMaxLength(255);
            user.Property(x => x.LastName).HasMaxLength(255);
            user.Property(x => x.Email).HasMaxLength(255);
            user.Property(x => x.Password).HasMaxLength(255);
            user.Property(x => x.Type).HasConversion<int>();
        });

        modelBuilder.Entity<TokenEntity>(token =>
        {
            token.ToTable("tokens");
            token.Property(x => x.Password).HasMaxLength(255);
            token.Property(x => x.ClientId).HasMaxLength(255);
            token.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<LanguageEntity>(language =>
        {
            language.ToTable("languages");
            language.HasIndex(x => x.LanguageCode).IsUnique();
            language.Property(x => x.Name).HasMaxLength(255);
            language.Property(x => x.LanguageName).HasMaxLength(255);
            language.Property(x => x.LanguageCode).HasMaxLength(16);
            language.HasOne(x => x.Icon)
                .WithMany()
                .HasForeignKey(x => x.IconId)
                .OnDelete(DeleteBehavior.SetNull);
            language.HasOne(x => x.Parent)
                .WithMany()
                .HasForeignKey(x => x.ParentId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<LanguageValueEntity>(languageValue =>
        {
            languageValue.ToTable("language_values");
            languageValue.HasKey(x => new { x.LanguageId, x.Key });
            languageValue.Property(x => x.Key).HasMaxLength(255);
            languageValue.HasOne(x => x.Language)
                .WithMany(x => x.Values)
                .HasForeignKey(x => x.LanguageId)
                .OnDelete(DeleteBehavior.Cascade);
            languageValue.HasOne(x => x.LanguageKey)
                .WithMany()
                .HasForeignKey(x => x.Key)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LanguageKeyEntity>(languageKey =>
        {
            languageKey.ToTable("language_keys");
            languageKey.HasKey(x => x.Key);
            languageKey.Property(x => x.Key).HasMaxLength(255);
            languageKey.Property(x => x.Description).HasMaxLength(1_000);
        });

        modelBuilder.Entity<PromptEntity>(prompt =>
        {
            prompt.ToTable("prompts");
            prompt.HasIndex(x => new { x.WebsiteId, x.Key }).IsUnique();
            prompt.Property(x => x.Name).HasMaxLength(255);
            prompt.Property(x => x.Key).HasMaxLength(255);
            prompt.Property(x => x.Description).HasMaxLength(1_000);
            prompt.HasOne(x => x.Website)
                .WithMany()
                .HasForeignKey(x => x.WebsiteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PromptInputEntity>(promptInput =>
        {
            promptInput.ToTable("prompt_inputs");
            promptInput.HasIndex(x => new { x.WebsiteId, x.PromptDate, x.PromptOrder }).IsUnique();
            promptInput.Property(x => x.TopicTitle).HasMaxLength(1_000);
            promptInput.Property(x => x.TemplateFilePath).HasMaxLength(1_000);
            promptInput.Property(x => x.ArticleFilePath).HasMaxLength(1_000);
            promptInput.Property(x => x.ImageFilePath).HasMaxLength(1_000);
            promptInput.Property(x => x.Status).HasMaxLength(32);
            promptInput.HasOne(x => x.Category)
                .WithMany()
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
            promptInput.HasOne(x => x.MediaFile)
                .WithMany()
                .HasForeignKey(x => x.MediaFileId)
                .OnDelete(DeleteBehavior.SetNull);
            promptInput.HasOne(x => x.Prompt)
                .WithMany(x => x.PromptInputs)
                .HasForeignKey(x => x.PromptId)
                .OnDelete(DeleteBehavior.SetNull);
            promptInput.HasOne(x => x.Website)
                .WithMany()
                .HasForeignKey(x => x.WebsiteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PromptPostEntity>(promptPost =>
        {
            promptPost.ToTable("prompt_posts");
            promptPost.HasIndex(x => x.PromptInputId).IsUnique();
            promptPost.Property(x => x.Slug).HasMaxLength(300);
            promptPost.Property(x => x.PostUrl).HasMaxLength(2_000);
            promptPost.Property(x => x.PublishResult).HasMaxLength(1_000);
            promptPost.HasOne(x => x.PromptInput)
                .WithOne(x => x.PromptPost)
                .HasForeignKey<PromptPostEntity>(x => x.PromptInputId)
                .OnDelete(DeleteBehavior.Cascade);
            promptPost.HasOne(x => x.Post)
                .WithMany()
                .HasForeignKey(x => x.PostId)
                .OnDelete(DeleteBehavior.SetNull);
            promptPost.HasOne(x => x.Website)
                .WithMany()
                .HasForeignKey(x => x.WebsiteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SocialPublicationEntity>(socialPublication =>
        {
            socialPublication.ToTable("social_publications");
            socialPublication.HasIndex(x => new { x.PromptInputId, x.Platform }).IsUnique();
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
            socialPublication.HasOne(x => x.PromptInput)
                .WithMany(x => x.SocialPublications)
                .HasForeignKey(x => x.PromptInputId)
                .OnDelete(DeleteBehavior.Cascade);
            socialPublication.HasOne(x => x.Website)
                .WithMany()
                .HasForeignKey(x => x.WebsiteId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
