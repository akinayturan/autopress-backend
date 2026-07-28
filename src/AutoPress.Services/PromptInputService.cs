using AutoPress.Models.PromptInputs;
using AutoPress.Query.Projections;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Services;

public sealed class PromptInputService(AppDbContext db, WebsiteService websites)
{
    public async Task<List<PromptInputDto>> ListAsync(
        string? status = null,
        DateOnly? promptDate = null,
        long? websiteId = null,
        CancellationToken cancellationToken = default)
    {
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        var query = db.PromptInputs
            .AsNoTracking()
            .Where(promptInput => promptInput.WebsiteId == resolvedWebsiteId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim().ToLower();
            query = query.Where(promptInput => promptInput.Status.ToLower() == normalizedStatus);
        }

        if (promptDate is not null)
        {
            query = query.Where(promptInput => promptInput.PromptDate == promptDate);
        }

        return await query
            .OrderByDescending(promptInput => promptInput.PromptDate)
            .ThenBy(promptInput => promptInput.PromptOrder)
            .ToPromptInputDtos()
            .ToListAsync(cancellationToken);
    }

    public async Task<PromptInputDto?> FindAsync(long id, long? websiteId = null, CancellationToken cancellationToken = default)
    {
        var resolvedWebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken);
        return await db.PromptInputs
            .AsNoTracking()
            .Where(promptInput => promptInput.Id == id && promptInput.WebsiteId == resolvedWebsiteId)
            .ToPromptInputDtos()
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<ResolvedPromptInputDto?> ResolvePromptAsync(long id, CancellationToken cancellationToken = default)
    {
        var promptInput = await db.PromptInputs
            .AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.Prompt)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (promptInput is null)
        {
            return null;
        }

        var prompt = promptInput.Prompt ?? await db.Prompts
            .AsNoTracking()
            .Where(x => x.WebsiteId == promptInput.WebsiteId && x.IsActive)
            .OrderBy(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (prompt is null)
        {
            return null;
        }

        var category = CategoryTitle(promptInput.Category);
        var topic = promptInput.TopicTitle ?? string.Empty;

        return new ResolvedPromptInputDto
        {
            PromptInputId = promptInput.Id,
            PromptId = prompt.Id,
            PromptName = prompt.Name,
            PromptKey = prompt.Key,
            PromptDate = promptInput.PromptDate,
            PromptTime = promptInput.PromptTime,
            PromptOrder = promptInput.PromptOrder,
            CategoryName = category,
            TopicTitle = promptInput.TopicTitle,
            Content = ResolvePromptContent(prompt.Content, promptInput.PromptDate, category, topic)
        };
    }

    private static string CategoryTitle(CategoryEntity? category)
        => category?.TitleEn ?? category?.TitleTr ?? category?.TitlePt ?? string.Empty;

    public async Task<PromptInputDto?> UpdateAsync(
        long id,
        UpsertPromptInputRequest request,
        CancellationToken cancellationToken = default)
    {
        var promptInput = await db.PromptInputs.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (promptInput is null)
        {
            return null;
        }

        promptInput.PromptDate = request.PromptDate;
        promptInput.PromptTime = request.PromptTime;
        promptInput.PromptOrder = request.PromptOrder;
        promptInput.PromptId = request.PromptId;
        promptInput.CategoryId = request.CategoryId;
        promptInput.TopicTitle = NormalizeOptional(request.TopicTitle);
        promptInput.TemplateFilePath = NormalizeRequired(request.TemplateFilePath, "TemplateFilePath");
        promptInput.ArticleFilePath = NormalizeOptional(request.ArticleFilePath);
        promptInput.ImageFilePath = NormalizeOptional(request.ImageFilePath);
        promptInput.MediaFileId = request.MediaFileId;
        promptInput.Status = NormalizeRequired(request.Status, "Status");
        promptInput.ScheduledAt = request.ScheduledAt;
        promptInput.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        return await FindAsync(id, promptInput.WebsiteId, cancellationToken);
    }

    public async Task<PromptInputDto?> LinkPostAsync(
        long id,
        LinkPromptInputPostRequest request,
        CancellationToken cancellationToken = default)
    {
        var promptInput = await db.PromptInputs
            .Include(x => x.PromptPost)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (promptInput is null)
        {
            return null;
        }

        var promptPost = promptInput.PromptPost ?? new PromptPostEntity
        {
            PromptInputId = id,
            WebsiteId = promptInput.WebsiteId,
            CreatedAt = DateTimeOffset.UtcNow
        };

        promptPost.PostId = request.PostId;
        promptPost.Slug = NormalizeOptional(request.Slug);
        promptPost.PostUrl = NormalizeOptional(request.PostUrl);
        promptPost.PublishedAt = request.PublishedAt;
        promptPost.PublishResult = NormalizeOptional(request.PublishResult);
        promptPost.UpdatedAt = DateTimeOffset.UtcNow;

        if (promptInput.PromptPost is null)
        {
            db.PromptPosts.Add(promptPost);
        }

        await db.SaveChangesAsync(cancellationToken);
        return await FindAsync(id, promptInput.WebsiteId, cancellationToken);
    }

    private static string NormalizeRequired(string value, string field)
    {
        var normalized = value.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException($"{field} is required.");
        }

        return normalized;
    }

    private static string? NormalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }

    private static string ResolvePromptContent(
        string promptTemplate,
        DateOnly promptDate,
        string category,
        string topic)
        => promptTemplate
            .Replace("{KATEGORİ}", category)
            .Replace("{MAKALE KONUSU}", topic)
            .Replace("{MAKALE_KONUSU}", topic)
            .Replace("{TARIH}", promptDate.ToString("yyyy-MM-dd"))
            .Replace("{TARiH}", promptDate.ToString("yyyy-MM-dd"));
}
