using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace AutoPress.Storage;

public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;

    public LocalFileStorage(IOptions<LocalUploadOptions> options, IHostEnvironment environment)
    {
        var configuredRoot = options.Value.RootPath;
        _rootPath = Path.GetFullPath(Path.IsPathRooted(configuredRoot)
            ? configuredRoot
            : Path.Combine(environment.ContentRootPath, configuredRoot));

        RequestPath = NormalizeRequestPath(options.Value.RequestPath);
        Directory.CreateDirectory(_rootPath);
    }

    public string RootPath => _rootPath;
    public string RequestPath { get; }

    public async Task<StoredFile> SaveAsync(
        Stream stream,
        string fileName,
        string contentType,
        DateTimeOffset? storageDate = null,
        CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var safeName = $"{Guid.NewGuid():N}{extension}";
        var dateFolder = (storageDate ?? DateTimeOffset.UtcNow).UtcDateTime.ToString("yyyy/MM");
        var relativePath = Path.Combine(dateFolder, safeName).Replace('\\', '/');
        var physicalDirectory = Path.Combine(_rootPath, dateFolder);
        var physicalPath = Path.Combine(_rootPath, relativePath);

        Directory.CreateDirectory(physicalDirectory);

        await using var target = new FileStream(
            physicalPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            FileOptions.Asynchronous);

        await stream.CopyToAsync(target, cancellationToken);

        return new StoredFile(
            Path.GetFileName(fileName),
            relativePath,
            $"{RequestPath}/{relativePath}",
            contentType,
            target.Length);
    }

    public Task DeleteAsync(string storagePath, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedPath = storagePath.Replace('/', Path.DirectorySeparatorChar);
        var physicalPath = Path.GetFullPath(Path.Combine(_rootPath, normalizedPath));
        var allowedPrefix = _rootPath.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (!physicalPath.StartsWith(allowedPrefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The requested file is outside the upload directory.");
        }

        if (File.Exists(physicalPath))
        {
            File.Delete(physicalPath);
        }

        return Task.CompletedTask;
    }

    private static string NormalizeRequestPath(string requestPath)
        => "/" + requestPath.Trim().Trim('/');
}
