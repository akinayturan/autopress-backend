using System.Data;
using System.Text.Json;
using AutoPress.Models.Posts;
using AutoPress.Models.Seo;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AutoPress.Services.PromptCron;

public sealed class PromptCronProcessor(
    AppDbContext db, PromptInputService prompts, PostService posts, SeoMetadataService seo,
    IFileStorage storage, IPromptCronProviders providers, IOptions<PromptCronOptions> options)
{
    private const string English = """
        Write an original English Eski Pano editorial article from the supplied topic and brief. Aim for 550–650 body words.
        Return only HTML: one <h1> title, one <p> subtitle, then the article with <p> and <h3> blocks. No attributes or other tags.
        Keep the specific angle and build the narrative around concrete details. Avoid formulaic nostalgia, invented quotations,
        precise unsupported historical claims, and generic headings. Do not translate yet.
        """;

    private const string Metadata = """
        Return one JSON object with exactly slug, seoTitle, seoDescription, seoTitleTr, seoDescriptionTr, seoTitlePt, seoDescriptionPt, imagePrompt, imageAltText as strings.
        Use an English lower-case hyphenated slug (at most 80 characters).
        For English (seoTitle, seoDescription), natural Turkish (seoTitleTr, seoDescriptionTr), and European Portuguese pt-PT (seoTitlePt, seoDescriptionPt),
        keep each SEO description strictly between 140 and 160 characters.
        Write an editorial landscape cover prompt faithful to the English story, including the phrases 'no text' and 'no logos'.
        Use period-appropriate details and natural light. Supply accurate English alternative text.
        """;

    internal async Task RunAsync(PromptCronRunEntity run, CancellationToken token)
    {
        if (run.PostId is not null)
        {
            await VerifyAsync(run, token);
            return;
        }

        var brief = await prompts.ResolvePromptAsync(run.PromptInputId, token)
            ?? throw new PromptCronProviderException("The stored prompt can no longer be resolved.", false);

        await StageAsync(run, "English", token);
        var english = Read<PromptCronText>(run.EnglishJson);
        if (english is null)
        {
            var text = await providers.WriteAsync(English, PromptCronArticle.Brief(brief.Content, brief.TopicTitle, brief.CategoryName), 6144, token);
            english = PromptCronArticle.Parse(text);
            var recent = await db.Posts.Where(post => post.WebsiteId == run.WebsiteId && post.PostType == "post"
                    && post.Status == PostStatus.Published && post.ContentEn != null)
                .OrderByDescending(post => post.PublishedAt).Take(100).Select(post => post.ContentEn!).ToListAsync(token);
            if (recent.Any(previous => PromptCronArticle.IsTooSimilar(english.Body, previous)))
                throw new PromptCronProviderException("The English article is too similar to a recent post.", true);

            run.EnglishJson = JsonSerializer.Serialize(english);
            await db.SaveChangesAsync(token);
        }

        await StageAsync(run, "Metadata", token);
        var metadata = Read<PromptCronMetadata>(run.MetadataJson);
        if (metadata is null)
        {
            var text = await providers.WriteAsync(Metadata, PromptCronArticle.HtmlSource(english), 2048, token);
            metadata = PromptCronArticle.Metadata(text);
            run.MetadataJson = JsonSerializer.Serialize(metadata);
            await db.SaveChangesAsync(token);
        }

        await StageAsync(run, "Turkish", token);
        var turkish = Read<PromptCronText>(run.TurkishJson);
        if (turkish is null)
        {
            turkish = await TranslateAsync(english, "natural Turkish (tr-TR)", token);
            run.TurkishJson = JsonSerializer.Serialize(turkish);
            await db.SaveChangesAsync(token);
        }

        await StageAsync(run, "Portuguese", token);
        var portuguese = Read<PromptCronText>(run.PortugueseJson);
        if (portuguese is null)
        {
            portuguese = await TranslateAsync(english, "European Portuguese from Portugal (pt-PT)", token);
            run.PortugueseJson = JsonSerializer.Serialize(portuguese);
            await db.SaveChangesAsync(token);
        }

        await StageAsync(run, "Cover", token);
        if (run.Cover is null)
        {
            var cover = await providers.GenerateCoverAsync(metadata.ImagePrompt, token);
            run.Cover = cover.Bytes;
            run.CoverType = cover.ContentType;
            await db.SaveChangesAsync(token);
        }

        await StageAsync(run, "Publishing", token);
        await PublishAsync(run, english, turkish, portuguese, metadata, token);
        await VerifyAsync(run, token);
    }

    private async Task<PromptCronText> TranslateAsync(PromptCronText english, string language, CancellationToken token)
    {
        var instruction = $"Translate the supplied English article into {language}. Translate the title, subtitle, headings and every paragraph. "
            + "Preserve the source facts and block order, but use natural phrasing. Return only the same h1, p and h3 HTML structure, without attributes.";
        var text = await providers.WriteAsync(instruction, PromptCronArticle.HtmlSource(english), 6144, token);
        return PromptCronArticle.Parse(text, english);
    }

    private async Task PublishAsync(PromptCronRunEntity run, PromptCronText en, PromptCronText tr, PromptCronText pt,
        PromptCronMetadata metadata, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var input = await db.PromptInputs.Include(item => item.PromptPost)
            .SingleAsync(item => item.Id == run.PromptInputId && item.WebsiteId == run.WebsiteId, token);
        if (input.Status != "Planned" || input.PromptPost?.PostId is not null || input.PromptDate != run.PromptDate)
            throw new PromptCronProviderException("The source prompt changed before publishing.", false);

        var (start, end) = PromptCronQueue.Bounds(run.PromptDate);
        var now = DateTimeOffset.UtcNow;
        var publishedCount = await db.Posts.CountAsync(post => post.WebsiteId == run.WebsiteId && post.PostType == "post"
            && post.PublishedAt >= start && post.PublishedAt < end
            && (post.Status == PostStatus.Published || (post.Status == PostStatus.Scheduled && post.PublishedAt <= now)), token);
        if (publishedCount >= PromptCronQueue.MaxArticlesPerDay)
            throw new PromptCronProviderException("The target date already has the maximum number of articles.", false);

        var publishedAt = input.ScheduledAt?.ToUniversalTime()
            ?? PromptCronQueue.ToUtc(input.PromptDate, input.PromptTime ?? TimeOnly.MinValue);
        if (publishedAt < start || publishedAt >= end || publishedAt > now)
            throw new PromptCronProviderException("The prompt's publication time is outside the due calendar date.", false);

        var slug = metadata.Slug;
        if (await db.Posts.AnyAsync(post => post.WebsiteId == run.WebsiteId && post.Slug == slug, token))
            throw new PromptCronProviderException("A post with the generated slug already exists.", false);

        var extension = run.CoverType switch
        {
            "image/jpeg" => ".jpg", "image/png" => ".png", "image/webp" => ".webp",
            _ => throw new PromptCronProviderException("The saved cover has an unsupported format.", false)
        };
        using var image = new MemoryStream(run.Cover!);
        var stored = await storage.SaveAsync(image, slug + extension, run.CoverType!, publishedAt, token);
        var commitStarted = false;
        try
        {
            var media = new MediaFileEntity
            {
                WebsiteId = run.WebsiteId, FileName = stored.FileName, StoragePath = stored.StoragePath,
                PublicUrl = stored.PublicUrl, ContentType = stored.ContentType, Size = stored.Size,
                AltText = metadata.ImageAltText, CreatedAt = now
            };
            db.MediaFiles.Add(media);
            await db.SaveChangesAsync(token);

            var post = await posts.CreateAsync(new UpsertPostRequest
            {
                WebsiteId = run.WebsiteId, Slug = slug, TitleEn = en.Title, TitleTr = tr.Title, TitlePt = pt.Title,
                SubtitleEn = en.Subtitle, SubtitleTr = tr.Subtitle, SubtitlePt = pt.Subtitle,
                ContentEn = en.Body, ContentTr = tr.Body, ContentPt = pt.Body,
                Status = PostStatus.Published, PublishedAt = publishedAt, FeaturedImageId = media.Id,
                CategoryIds = input.CategoryId is { } category ? [category] : []
            }, token);

            var languages = await db.Languages.AsNoTracking()
                .Where(language => language.LanguageCode == "en" || language.LanguageCode == "tr" || language.LanguageCode == "pt")
                .ToDictionaryAsync(language => language.LanguageCode, language => language.Id, token);

            var seoEntries = new (string Code, string? Title, string? Description)[]
            {
                ("en", metadata.SeoTitle, metadata.SeoDescription),
                ("tr", metadata.SeoTitleTr, metadata.SeoDescriptionTr),
                ("pt", metadata.SeoTitlePt, metadata.SeoDescriptionPt)
            };

            foreach (var (code, title, description) in seoEntries)
            {
                if (languages.TryGetValue(code, out var languageId) && !string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(description))
                    await seo.CreateAsync(new UpsertSeoMetadataRequest
                    {
                        WebsiteId = run.WebsiteId, EntityType = "post", EntityId = post.Id, LanguageId = languageId,
                        Title = title, Description = description, ImageMediaFileId = media.Id
                    }, token);
            }

            var publicUrl = options.Value.PublicBaseUrl.TrimEnd('/') + "/" + Uri.EscapeDataString(post.Slug);
            input.Status = "Published";
            input.MediaFileId = media.Id;
            input.ImageFilePath = stored.PublicUrl.TrimStart('/');
            input.UpdatedAt = now;
            var link = input.PromptPost ?? new PromptPostEntity { PromptInput = input, WebsiteId = run.WebsiteId, CreatedAt = now };
            link.PostId = post.Id;
            link.Slug = post.Slug;
            link.PostUrl = publicUrl;
            link.PublishedAt = publishedAt;
            link.PublishResult = "Published by Prompt Cron.";
            link.UpdatedAt = now;
            if (input.PromptPost is null) db.PromptPosts.Add(link);

            run.PostId = post.Id;
            run.PostUrl = publicUrl;
            run.Cover = null;
            await StageAsync(run, "Verifying", token);
            commitStarted = true;
            await transaction.CommitAsync(token);
        }
        catch
        {
            if (!commitStarted)
                await storage.DeleteAsync(stored.StoragePath, CancellationToken.None);
            throw;
        }
    }

    private async Task VerifyAsync(PromptCronRunEntity run, CancellationToken token)
    {
        await StageAsync(run, "Verifying", token);
        if (!await providers.IsPublicAsync(run.PostUrl!, token))
            throw new PromptCronProviderException("The post was saved, but its public page is not reachable yet.", true);

        run.Status = "Published";
        run.Stage = "Complete";
        run.Error = null;
        run.LeaseId = null;
        run.LeaseUntil = null;
        run.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(token);
    }

    private Task StageAsync(PromptCronRunEntity run, string stage, CancellationToken token)
    {
        run.Stage = stage;
        run.UpdatedAt = DateTimeOffset.UtcNow;
        return db.SaveChangesAsync(token);
    }

    private static T? Read<T>(string? value) => value is null ? default : JsonSerializer.Deserialize<T>(value);
}
