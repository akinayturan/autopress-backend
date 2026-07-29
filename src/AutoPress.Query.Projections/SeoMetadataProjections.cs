using AutoPress.Models.Seo;
using AutoPress.Storage.Entities;

namespace AutoPress.Query.Projections;

public static class SeoMetadataProjections
{
    public static IQueryable<SeoMetadataDto> ToSeoMetadataDtos(this IQueryable<SeoMetadataEntity> query)
        => query.Select(metadata => new SeoMetadataDto
        {
            Id = metadata.Id,
            WebsiteId = metadata.WebsiteId,
            WebsiteName = metadata.Website.Name,
            EntityType = metadata.EntityType,
            EntityId = metadata.EntityId,
            LanguageId = metadata.LanguageId,
            LanguageCode = metadata.Language.LanguageCode,
            Language = new()
            {
                Id = metadata.Language.Id,
                Name = metadata.Language.Name,
                LanguageName = metadata.Language.LanguageName,
                LanguageCode = metadata.Language.LanguageCode,
                Priority = metadata.Language.Priority,
                Enabled = metadata.Language.Enabled,
                Icon = metadata.Language.Icon == null ? null : new()
                {
                    Id = metadata.Language.Icon.Id,
                    AccessUrl = metadata.Language.Icon.PublicUrl
                },
                CreatedAt = metadata.Language.CreatedAt,
                UpdatedAt = metadata.Language.UpdatedAt
            },
            Title = metadata.Title,
            Description = metadata.Description,
            CanonicalPath = metadata.CanonicalPath,
            Robots = metadata.Robots,
            ImageMediaFileId = metadata.ImageMediaFileId,
            ImageMediaFile = metadata.ImageMediaFile == null ? null : new()
            {
                Id = metadata.ImageMediaFile.Id,
                WebsiteId = metadata.ImageMediaFile.WebsiteId,
                WordPressId = metadata.ImageMediaFile.WordPressId,
                FileName = metadata.ImageMediaFile.FileName,
                StoragePath = metadata.ImageMediaFile.StoragePath,
                PublicUrl = metadata.ImageMediaFile.PublicUrl,
                ContentType = metadata.ImageMediaFile.ContentType,
                Size = metadata.ImageMediaFile.Size,
                AltText = metadata.ImageMediaFile.AltText,
                CreatedAt = metadata.ImageMediaFile.CreatedAt
            },
            CreatedAt = metadata.CreatedAt,
            UpdatedAt = metadata.UpdatedAt
        });
}
