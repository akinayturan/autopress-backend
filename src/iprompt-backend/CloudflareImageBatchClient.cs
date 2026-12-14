using System.Globalization;

namespace EskipanoPromptGenerator;

public sealed class CloudflareImageBatchClient
{
    public async Task<int> GenerateImagesFromPublishListAsync(string publishListCsvPath, string outputDirectory, string? apiToken, string? accountId, int? maxImageCount = null, string? publishDateFilter = null, string? aspectRatioValue = null)
    {
        if (string.IsNullOrWhiteSpace(publishListCsvPath))
        {
            throw new ArgumentException("Publish list CSV path cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(outputDirectory))
        {
            throw new ArgumentException("Output directory name cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(apiToken))
        {
            throw new ArgumentException("CLOUDFLARE_API_TOKEN was not found. Pass it with --cf-api-token or set CLOUDFLARE_API_TOKEN.");
        }

        if (string.IsNullOrWhiteSpace(accountId))
        {
            throw new ArgumentException("CLOUDFLARE_ACCOUNT_ID was not found. Pass it with --cf-account-id or set CLOUDFLARE_ACCOUNT_ID.");
        }

        var (width, height) = aspectRatioValue?.Trim() switch
        {
            null or "" or "4:3" => (1024, 768),
            "1:1" => (1024, 1024),
            "16:9" => (1024, 576),
            "9:16" => (576, 1024),
            "3:4" => (768, 1024),
            _ => throw new ArgumentException($"Unsupported --aspect-ratio '{aspectRatioValue}'. Use 1:1, 16:9, 9:16, 4:3, or 3:4.")
        };

        var resolvedCsv = ResolveCsvPath(publishListCsvPath)
            ?? throw new FileNotFoundException($"Publish list file was not found: {publishListCsvPath}");

        var document = PublishListCsvDocument.Load(resolvedCsv);
        document.EnsureColumn("Article_File");
        document.EnsureColumn("Image_File");
        document.EnsureColumn("Publish_Result");

        var csvDirectory = Path.GetDirectoryName(resolvedCsv) ?? Directory.GetCurrentDirectory();
        var outputRoot = OutputLayout.ResolveOutputDirectoryFromPublishList(resolvedCsv, outputDirectory);
        Directory.CreateDirectory(outputRoot);

        var rows = ReadRows(document, csvDirectory, outputRoot)
            .OrderBy(x => x.PublishDate)
            .ThenBy(x => x.Row.RowIndex)
            .ToList();

        Console.WriteLine($"Publish list loaded: {rows.Count} records");

        var normalizedDateFilter = NormalizeDateFilter(publishDateFilter);
        if (!string.IsNullOrWhiteSpace(normalizedDateFilter))
        {
            rows = rows
                .Where(row => string.Equals(OutputLayout.BuildDateFolder(row.PublishDate), normalizedDateFilter, StringComparison.Ordinal))
                .ToList();
            Console.WriteLine($"Date filter: {normalizedDateFilter}");
        }

        if (maxImageCount.HasValue)
        {
            rows = rows.Take(maxImageCount.Value).ToList();
        }

        Console.WriteLine($"Records to process: {rows.Count}");

        using var httpClient = new HttpClient();
        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(10));
        var imageGenerator = new CloudflareImageGeneratorClient();
        var processedCount = 0;
        var failedCount = 0;
        var current = 0;

        foreach (var item in rows)
        {
            current++;

            try
            {
                if (!File.Exists(item.ArticlePath))
                {
                    throw new FileNotFoundException($"Article file was not found: {item.ArticlePath}");
                }

                var content = await File.ReadAllTextAsync(item.ArticlePath, cts.Token).ConfigureAwait(false);
                var article = ArticleDocumentParser.Parse(content);
                if (string.IsNullOrWhiteSpace(article.ImagePrompt))
                {
                    item.Row.SetValue(document, "Publish_Result", "IMAGE_ERROR: Image prompt was not found in article.");
                    failedCount++;
                    Console.WriteLine(" -> Skipped: image prompt not found");
                    continue;
                }

                Console.WriteLine($"[{current}/{rows.Count}] Processing images: Date={item.PublishDate:yyyy-MM-dd HH:mm:ss} | Prompt={article.ImagePrompt}");

                var imageResult = await imageGenerator.GenerateImageAsync(
                    httpClient, cts.Token, article.ImagePrompt, apiToken, accountId, width, height).ConfigureAwait(false);

                var imagePath = Path.Combine(item.OutputDateDirectory, OutputLayout.BuildImageFileName(item.Sequence, imageResult.FileExtension));
                Directory.CreateDirectory(item.OutputDateDirectory);
                await File.WriteAllBytesAsync(imagePath, imageResult.Bytes, cts.Token).ConfigureAwait(false);

                item.Row.SetValue(document, "Article_File", Path.GetRelativePath(csvDirectory, item.ArticlePath));
                item.Row.SetValue(document, "Image_File", Path.GetRelativePath(csvDirectory, imagePath));
                item.Row.SetValue(document, "Publish_Result", "IMAGE_READY");
                processedCount++;
                Console.WriteLine($" -> Done: {imagePath}");
            }
            catch (Exception ex)
            {
                item.Row.SetValue(document, "Publish_Result", $"IMAGE_ERROR: {ex.Message}");
                failedCount++;
                Console.WriteLine($" -> Error: {ex.Message}");
            }
        }

        document.Save();

        if (failedCount > 0)
        {
            Console.WriteLine($"Process completed. Successful: {processedCount}, Failed: {failedCount}");
        }
        else
        {
            Console.WriteLine($"Process completed. Total successful: {processedCount}. Files were written to '{outputRoot}'.");
        }

        return processedCount;
    }

    private static List<ImagePublishRow> ReadRows(PublishListCsvDocument document, string csvDirectory, string outputRoot)
    {
        var rows = new List<ImagePublishRow>();
        var dateCounters = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in document.Rows)
        {
            var publishDateRaw = row.GetValue(document, "Yayin_Tarihi", "PublicationDate", "date", "publishdate");
            var topic = row.GetValue(document, "Konu_Basligi", "Topic", "Subject");
            var articleFile = row.GetValue(document, "Article_File", "ArticleFile");

            if (!TryParsePublishDate(publishDateRaw, out var publishDate) || string.IsNullOrWhiteSpace(topic))
            {
                continue;
            }

            var dateFolder = OutputLayout.BuildDateFolder(publishDate);
            if (!dateCounters.TryGetValue(dateFolder, out var index))
            {
                index = 0;
            }

            index++;
            dateCounters[dateFolder] = index;

            var outputDateDirectory = Path.Combine(outputRoot, dateFolder);
            var articlePath = ResolveArticlePath(articleFile, csvDirectory, outputDateDirectory, index);

            rows.Add(new ImagePublishRow
            {
                Row = row,
                PublishDate = publishDate,
                Topic = topic,
                Sequence = index,
                ArticlePath = articlePath,
                OutputDateDirectory = outputDateDirectory
            });
        }

        return rows;
    }

    private static string ResolveArticlePath(string articleFile, string csvDirectory, string outputDateDirectory, int index)
    {
        if (!string.IsNullOrWhiteSpace(articleFile))
        {
            return Path.IsPathRooted(articleFile)
                ? articleFile
                : Path.GetFullPath(Path.Combine(csvDirectory, articleFile));
        }

        return Path.Combine(outputDateDirectory, OutputLayout.BuildArticleFileName(index));
    }

    private static string? ResolveCsvPath(string csvPath)
    {
        if (string.IsNullOrWhiteSpace(csvPath))
        {
            return null;
        }

        var candidates = new List<string>
        {
            csvPath,
            Path.GetFullPath(csvPath),
            Path.Combine(Directory.GetCurrentDirectory(), csvPath),
            Path.Combine(AppContext.BaseDirectory, csvPath)
        };

        return candidates
            .Select(Path.GetFullPath)
            .FirstOrDefault(File.Exists);
    }

    private static bool TryParsePublishDate(string value, out DateTime publishDate)
    {
        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out publishDate) ||
               DateTime.TryParseExact(value, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out publishDate);
    }

    private static string? NormalizeDateFilter(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (DateTime.TryParseExact(value, new[] { "yyyy-MM-dd", "yyyy/MM/dd", "dd.MM.yyyy", "dd/MM/yyyy" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return parsedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDate))
        {
            return parsedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        throw new ArgumentException($"Invalid --date value '{value}'. Expected formats like 2026-03-10.");
    }

    private sealed class ImagePublishRow
    {
        public PublishListCsvRow Row { get; set; } = null!;
        public DateTime PublishDate { get; set; }
        public string Topic { get; set; } = string.Empty;
        public int Sequence { get; set; }
        public string ArticlePath { get; set; } = string.Empty;
        public string OutputDateDirectory { get; set; } = string.Empty;
    }
}
