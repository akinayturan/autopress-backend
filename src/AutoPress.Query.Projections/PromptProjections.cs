using AutoPress.Models.Prompts;
using AutoPress.Storage.Entities;

namespace AutoPress.Query.Projections;

public static class PromptProjections
{
    public static IQueryable<PromptDto> ToPromptDtos(this IQueryable<PromptEntity> query)
        => query.Select(prompt => new PromptDto
        {
            Id = prompt.Id,
            WebsiteId = prompt.WebsiteId,
            Name = prompt.Name,
            Key = prompt.Key,
            Description = prompt.Description,
            Content = prompt.Content,
            IsActive = prompt.IsActive,
            CreatedAt = prompt.CreatedAt,
            UpdatedAt = prompt.UpdatedAt
        });
}
