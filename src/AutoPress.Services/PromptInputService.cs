using AutoPress.Models.PromptInputs;
using AutoPress.Query.Projections;
using AutoPress.Storage;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Services;

public sealed class PromptInputService(AppDbContext db)
{
    public Task<List<PromptInputDto>> ListAsync(string? status = null, CancellationToken cancellationToken = default)
    {
        var query = db.PromptInputs
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim().ToLower();
            query = query.Where(promptInput => promptInput.Status.ToLower() == normalizedStatus);
        }

        return query
            .OrderByDescending(promptInput => promptInput.PromptDate)
            .ThenBy(promptInput => promptInput.PromptOrder)
            .ToPromptInputDtos()
            .ToListAsync(cancellationToken);
    }

    public Task<PromptInputDto?> FindAsync(long id, CancellationToken cancellationToken = default)
        => db.PromptInputs
            .AsNoTracking()
            .Where(promptInput => promptInput.Id == id)
            .ToPromptInputDtos()
            .SingleOrDefaultAsync(cancellationToken);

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
        return await FindAsync(id, cancellationToken);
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
}
