using AutoPress.Models.Websites;
using AutoPress.Storage.Entities;

namespace AutoPress.Query.Projections;

public static class WebsiteProjections
{
    public static IQueryable<WebsiteDto> ToWebsiteDtos(this IQueryable<WebsiteEntity> query)
        => query.Select(website => new WebsiteDto
        {
            Id = website.Id,
            Name = website.Name,
            Slug = website.Slug,
            Domain = website.Domain,
            DefaultLanguageCode = website.DefaultLanguageCode,
            GoogleAnalyticsId = website.GoogleAnalyticsId,
            GoogleSiteVerification = website.GoogleSiteVerification,
            YandexVerification = website.YandexVerification,
            LogoMediaFileId = website.LogoMediaFileId,
            LogoMediaFile = website.LogoMediaFile == null ? null : new()
            {
                Id = website.LogoMediaFile.Id,
                WordPressId = website.LogoMediaFile.WordPressId,
                FileName = website.LogoMediaFile.FileName,
                StoragePath = website.LogoMediaFile.StoragePath,
                PublicUrl = website.LogoMediaFile.PublicUrl,
                ContentType = website.LogoMediaFile.ContentType,
                Size = website.LogoMediaFile.Size,
                AltText = website.LogoMediaFile.AltText,
                CreatedAt = website.LogoMediaFile.CreatedAt
            },
            DefaultSocialImageMediaFileId = website.DefaultSocialImageMediaFileId,
            DefaultSocialImageMediaFile = website.DefaultSocialImageMediaFile == null ? null : new()
            {
                Id = website.DefaultSocialImageMediaFile.Id,
                WebsiteId = website.DefaultSocialImageMediaFile.WebsiteId,
                WordPressId = website.DefaultSocialImageMediaFile.WordPressId,
                FileName = website.DefaultSocialImageMediaFile.FileName,
                StoragePath = website.DefaultSocialImageMediaFile.StoragePath,
                PublicUrl = website.DefaultSocialImageMediaFile.PublicUrl,
                ContentType = website.DefaultSocialImageMediaFile.ContentType,
                Size = website.DefaultSocialImageMediaFile.Size,
                AltText = website.DefaultSocialImageMediaFile.AltText,
                CreatedAt = website.DefaultSocialImageMediaFile.CreatedAt
            },
            IsActive = website.IsActive,
            IsDefault = website.IsDefault,
            CreatedAt = website.CreatedAt,
            UpdatedAt = website.UpdatedAt
        });
}
