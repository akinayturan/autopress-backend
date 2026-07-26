using AutoPress.Models.Languages;
using AutoPress.Storage.Entities;

namespace AutoPress.Query.Projections;

public static class LanguageProjections
{
    public static IQueryable<LanguageDto> ToLanguageDtos(this IQueryable<LanguageEntity> query)
        => query.Select(language => new LanguageDto
        {
            Id = language.Id,
            Name = language.Name,
            LanguageName = language.LanguageName,
            LanguageCode = language.LanguageCode,
            Priority = language.Priority,
            Enabled = language.Enabled,
            Icon = language.Icon == null
                ? null
                : new FileReferenceDto
                {
                    Id = language.Icon.Id,
                    AccessUrl = language.Icon.PublicUrl
                },
            Parent = language.Parent == null
                ? null
                : new LanguageDto
                {
                    Id = language.Parent.Id,
                    Name = language.Parent.Name,
                    LanguageName = language.Parent.LanguageName,
                    LanguageCode = language.Parent.LanguageCode,
                    Priority = language.Parent.Priority,
                    Enabled = language.Parent.Enabled,
                    Icon = language.Parent.Icon == null
                        ? null
                        : new FileReferenceDto
                        {
                            Id = language.Parent.Icon.Id,
                            AccessUrl = language.Parent.Icon.PublicUrl
                        },
                    CreatedAt = language.Parent.CreatedAt,
                    UpdatedAt = language.Parent.UpdatedAt
                },
            CreatedAt = language.CreatedAt,
            UpdatedAt = language.UpdatedAt
        });
}
