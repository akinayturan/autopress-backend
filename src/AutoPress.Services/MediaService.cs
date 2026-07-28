using AutoPress.Models.Media;
using AutoPress.Query.Projections;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Services;

public sealed class MediaService(AppDbContext db, IFileStorage fileStorage, WebsiteService websites)
{
    public async Task<MediaFileDto> UploadAsync(
        Stream stream,
        string fileName,
        string contentType,
        string? altText,
        DateTimeOffset? storageDate = null,
        long? websiteId = null,
        CancellationToken cancellationToken = default)
    {
        var stored = await fileStorage.SaveAsync(stream, fileName, contentType, storageDate, cancellationToken);
        var entity = new MediaFileEntity
        {
            WebsiteId = await websites.ResolveIdAsync(websiteId, cancellationToken),
            FileName = stored.FileName,
            StoragePath = stored.StoragePath,
            PublicUrl = stored.PublicUrl,
            ContentType = stored.ContentType,
            Size = stored.Size,
            AltText = altText?.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.MediaFiles.Add(entity);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await fileStorage.DeleteAsync(stored.StoragePath, cancellationToken);
            throw;
        }

        return await db.MediaFiles.AsNoTracking()
            .Where(file => file.Id == entity.Id)
            .ToMediaFileDtos()
            .SingleAsync(cancellationToken);
    }
}
