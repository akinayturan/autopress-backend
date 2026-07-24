namespace AutoPress.Storage;

public interface IFileStorage
{
    string RootPath { get; }
    string RequestPath { get; }

    Task<StoredFile> SaveAsync(
        Stream stream,
        string fileName,
        string contentType,
        DateTimeOffset? storageDate = null,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(string storagePath, CancellationToken cancellationToken = default);
}

public sealed record StoredFile(
    string FileName,
    string StoragePath,
    string PublicUrl,
    string ContentType,
    long Size);
