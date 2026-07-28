using AutoPress.Models.Media;
using AutoPress.Storage.Entities;

namespace AutoPress.Query.Projections;

public static class MediaFileProjections
{
    public static IQueryable<MediaFileDto> ToMediaFileDtos(this IQueryable<MediaFileEntity> query)
        => query.Select(file => new MediaFileDto
        {
            Id = file.Id,
            WebsiteId = file.WebsiteId,
            WordPressId = file.WordPressId,
            FileName = file.FileName,
            StoragePath = file.StoragePath,
            PublicUrl = file.PublicUrl,
            ContentType = file.ContentType,
            Size = file.Size,
            AltText = file.AltText,
            CreatedAt = file.CreatedAt
        });
}
