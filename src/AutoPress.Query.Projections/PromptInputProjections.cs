using AutoPress.Models.PromptInputs;
using AutoPress.Storage.Entities;

namespace AutoPress.Query.Projections;

public static class PromptInputProjections
{
    public static IQueryable<PromptInputDto> ToPromptInputDtos(this IQueryable<PromptInputEntity> query)
        => query.Select(promptInput => new PromptInputDto
        {
            Id = promptInput.Id,
            WebsiteId = promptInput.WebsiteId,
            PromptDate = promptInput.PromptDate,
            PromptTime = promptInput.PromptTime,
            PromptOrder = promptInput.PromptOrder,
            PromptId = promptInput.PromptId,
            PromptName = promptInput.Prompt == null ? null : promptInput.Prompt.Name,
            PromptKey = promptInput.Prompt == null ? null : promptInput.Prompt.Key,
            CategoryId = promptInput.CategoryId,
            CategoryName = promptInput.Category == null
                ? null
                : promptInput.Category.TitleEn ?? promptInput.Category.TitleTr ?? promptInput.Category.TitlePt,
            CategorySlug = promptInput.Category == null ? null : promptInput.Category.Slug,
            TopicTitle = promptInput.TopicTitle,
            TemplateFilePath = promptInput.TemplateFilePath,
            ArticleFilePath = promptInput.ArticleFilePath,
            ImageFilePath = promptInput.ImageFilePath,
            MediaFileId = promptInput.MediaFileId,
            MediaFileName = promptInput.MediaFile == null ? null : promptInput.MediaFile.FileName,
            MediaPublicUrl = promptInput.MediaFile == null ? null : promptInput.MediaFile.PublicUrl,
            Status = promptInput.Status,
            ScheduledAt = promptInput.ScheduledAt,
            PostId = promptInput.PromptPost == null ? null : promptInput.PromptPost.PostId,
            PostSlug = promptInput.PromptPost == null ? null : promptInput.PromptPost.Slug,
            PostUrl = promptInput.PromptPost == null ? null : promptInput.PromptPost.PostUrl,
            PublishedAt = promptInput.PromptPost == null ? null : promptInput.PromptPost.PublishedAt,
            CreatedAt = promptInput.CreatedAt,
            UpdatedAt = promptInput.UpdatedAt
        });
}
