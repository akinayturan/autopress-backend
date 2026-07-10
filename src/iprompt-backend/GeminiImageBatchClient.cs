using System.Globalization;

namespace EskipanoPromptGenerator;

public sealed class GeminiImageBatchClient
{
    private const string GeminiProviderName = "gemini";
    private const string BflProviderName = "bfl";
    private const string HuggingFaceProviderName = "huggingface";
    private const string CloudflareProviderName = "cloudflare";
    private const string AIHordeProviderName = "aihorde";
    private const string DefaultImageModelName = "gemini-2.5-flash-image";

    public async Task<int> GenerateImagesFromPublishListAsync(string publishListCsvPath, string outputDirectory, string? apiKey, int? maxImageCount = null, string? publishDateFilter = null, string? imageModelName = null, string? imageProvider = null, string? secondaryCredential = null, string? aspectRatioValue = null)
    {
        if (string.IsNullOrWhiteSpace(publishListCsvPath))
        {
            throw new ArgumentException("Publish list CSV path cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(outputDirectory))
        {
            throw new ArgumentException("Output directory name cannot be empty.");
        }

        var normalizedImageProvider = NormalizeImageProvider(imageProvider);
        var aspectRatio = ImageAspectRatioOptions.Parse(aspectRatioValue);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw normalizedImageProvider == BflProviderName
                ? new ArgumentException("BFL_API_KEY was not found. Pass it with --bfl-api-key/--api-key or set BFL_API_KEY.")
                : normalizedImageProvider == HuggingFaceProviderName
                ? new ArgumentException("HF_TOKEN was not found. Pass it with --hf-token/--api-key or set HF_TOKEN/HUGGINGFACE_API_KEY.")
                : normalizedImageProvider == CloudflareProviderName
                    ? new ArgumentException("CLOUDFLARE_API_TOKEN was not found. Pass it with --cf-api-token/--api-key or set CLOUDFLARE_API_TOKEN.")
                : normalizedImageProvider == AIHordeProviderName
                    ? new ArgumentException("AI_HORDE_API_KEY was not found. Pass it with --aihorde-api-key/--api-key or set AI_HORDE_API_KEY/AIHORDE_API_KEY.")
                : new ArgumentException("GEMINI_API_KEY was not found. Pass it as an argument or set it as an environment variable.");
        }

        if (normalizedImageProvider == CloudflareProviderName && string.IsNullOrWhiteSpace(secondaryCredential))
        {
            throw new ArgumentException("CLOUDFLARE_ACCOUNT_ID was not found. Pass it with --cf-account-id or set CLOUDFLARE_ACCOUNT_ID.");
        }

        if (normalizedImageProvider == CloudflareProviderName && aspectRatio != null)
        {
            throw new ArgumentException("Cloudflare image generation does not currently support --aspect-ratio in this project.");
        }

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
        var imageGenerator = new GeminiImageGeneratorClient();
        var processedCount = 0;
        var failedCount = 0;
        var current = 0;
        var abortedDueToQuota = false;
        var abortedDueToDeprecatedHuggingFaceModel = false;
        var abortedDueToAIHordeKudos = false;
        var abortedDueToAIHordeRateLimit = false;
        TimeSpan? suggestedRetryDelay = null;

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

                var imageResult = normalizedImageProvider == HuggingFaceProviderName
                    ? await new HuggingFaceImageGeneratorClient().GenerateImageAsync(
                        httpClient,
                        cts.Token,
                        article.ImagePrompt,
                        apiKey,
                        imageModelName,
                        aspectRatio).ConfigureAwait(false)
                    : normalizedImageProvider == BflProviderName
                        ? await new BflImageGeneratorClient().GenerateImageAsync(
                            httpClient,
                            cts.Token,
                            article.ImagePrompt,
                            apiKey,
                            imageModelName,
                            aspectRatio).ConfigureAwait(false)
                    : normalizedImageProvider == CloudflareProviderName
                        ? await new CloudflareImageGeneratorClient().GenerateImageAsync(
                            httpClient,
                            cts.Token,
                            article.ImagePrompt,
                            apiKey,
                            secondaryCredential!,
                            imageModelName).ConfigureAwait(false)
                    : normalizedImageProvider == AIHordeProviderName
                        ? await new AIHordeImageGeneratorClient().GenerateImageAsync(
                            httpClient,
                            cts.Token,
                            article.ImagePrompt,
                            apiKey,
                            imageModelName,
                            aspectRatio).ConfigureAwait(false)
                    : await imageGenerator.GenerateImageAsync(
                        httpClient,
                        cts.Token,
                        article.ImagePrompt,
                        apiKey,
                        string.IsNullOrWhiteSpace(imageModelName) ? DefaultImageModelName : imageModelName,
                        aspectRatio).ConfigureAwait(false);

                var imagePath = Path.Combine(item.OutputDateDirectory, OutputLayout.BuildImageFileName(item.Sequence, imageResult.FileExtension));
                Directory.CreateDirectory(item.OutputDateDirectory);
                await File.WriteAllBytesAsync(imagePath, imageResult.Bytes, cts.Token).ConfigureAwait(false);

                item.Row.SetValue(document, "Article_File", Path.GetRelativePath(csvDirectory, item.ArticlePath));
                item.Row.SetValue(document, "Image_File", Path.GetRelativePath(csvDirectory, imagePath));
                item.Row.SetValue(document, "Publish_Result", "IMAGE_READY");
                processedCount++;
                Console.WriteLine($" -> Done: {imagePath}");
            }
            catch (GeminiImageApiException ex) when (ex.IsDailyQuotaExhausted)
            {
                item.Row.SetValue(document, "Publish_Result", BuildQuotaErrorResult(ex));
                failedCount++;
                abortedDueToQuota = true;
                suggestedRetryDelay = ex.RetryDelay;
                Console.WriteLine($" -> Error: {BuildQuotaConsoleMessage(ex)}");
                break;
            }
            catch (HuggingFaceImageApiException ex) when (ex.IsDeprecatedModel)
            {
                item.Row.SetValue(document, "Publish_Result", BuildDeprecatedHuggingFaceModelResult());
                failedCount++;
                abortedDueToDeprecatedHuggingFaceModel = true;
                Console.WriteLine(" -> Error: Hugging Face model is deprecated for the selected provider. Pick another --image-model.");
                break;
            }
            catch (AIHordeImageApiException ex) when (ex.IsKudosUpfront)
            {
                item.Row.SetValue(document, "Publish_Result", BuildAIHordeKudosResult());
                failedCount++;
                abortedDueToAIHordeKudos = true;
                Console.WriteLine(" -> Error: AI Horde requires kudos for this request profile. Use a registered AI Horde API key or another provider.");
                break;
            }
            catch (AIHordeImageApiException ex) when (ex.IsRateLimited)
            {
                item.Row.SetValue(document, "Publish_Result", BuildAIHordeRateLimitResult());
                failedCount++;
                abortedDueToAIHordeRateLimit = true;
                Console.WriteLine(" -> Error: AI Horde rate limit reached. Retry shortly.");
                break;
            }
            catch (Exception ex)
            {
                item.Row.SetValue(document, "Publish_Result", $"IMAGE_ERROR: {ex.Message}");
                failedCount++;
                Console.WriteLine($" -> Error: {ex.Message}");
            }
        }

        if (abortedDueToQuota)
        {
            for (var i = current; i < rows.Count; i++)
            {
                rows[i].Row.SetValue(document, "Publish_Result", BuildDeferredQuotaResult(suggestedRetryDelay));
            }
        }
        else if (abortedDueToDeprecatedHuggingFaceModel)
        {
            for (var i = current; i < rows.Count; i++)
            {
                rows[i].Row.SetValue(document, "Publish_Result", "IMAGE_PENDING: Skipped because the selected Hugging Face model is deprecated for this provider.");
            }
        }
        else if (abortedDueToAIHordeKudos)
        {
            for (var i = current; i < rows.Count; i++)
            {
                rows[i].Row.SetValue(document, "Publish_Result", "IMAGE_PENDING: Skipped because AI Horde required upfront kudos for this run.");
            }
        }
        else if (abortedDueToAIHordeRateLimit)
        {
            for (var i = current; i < rows.Count; i++)
            {
                rows[i].Row.SetValue(document, "Publish_Result", "IMAGE_PENDING: Skipped because AI Horde rate limit was reached earlier in this run.");
            }
        }

        document.Save();

        if (abortedDueToQuota)
        {
            Console.WriteLine($"Process stopped early because the Gemini daily image quota is exhausted. Successful: {processedCount}, Failed: {failedCount}, Deferred: {rows.Count - current}");
        }
        else if (abortedDueToDeprecatedHuggingFaceModel)
        {
            Console.WriteLine($"Process stopped early because the selected Hugging Face model is deprecated. Successful: {processedCount}, Failed: {failedCount}, Deferred: {rows.Count - current}");
        }
        else if (abortedDueToAIHordeKudos)
        {
            Console.WriteLine($"Process stopped early because AI Horde required upfront kudos. Successful: {processedCount}, Failed: {failedCount}, Deferred: {rows.Count - current}");
        }
        else if (abortedDueToAIHordeRateLimit)
        {
            Console.WriteLine($"Process stopped early because AI Horde rate limit was reached. Successful: {processedCount}, Failed: {failedCount}, Deferred: {rows.Count - current}");
        }
        else if (failedCount > 0)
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

    private static string NormalizeImageProvider(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return GeminiProviderName;
        }

        return value.Trim().ToLowerInvariant() switch
        {
            "gemini" or "google" or "google-gemini" => GeminiProviderName,
            "bfl" or "black-forest-labs" or "flux" => BflProviderName,
            "huggingface" or "hf" => HuggingFaceProviderName,
            "cloudflare" or "workers-ai" or "cf" => CloudflareProviderName,
            "aihorde" or "ai-horde" or "horde" => AIHordeProviderName,
            _ => throw new ArgumentException($"Unsupported --image-provider value '{value}'. Supported values: gemini, bfl, huggingface, cloudflare, aihorde.")
        };
    }

    private static string BuildQuotaErrorResult(GeminiImageApiException ex)
    {
        var retrySuffix = ex.RetryDelay.HasValue
            ? $" Retry after about {Math.Ceiling(ex.RetryDelay.Value.TotalSeconds)}s or when quota resets."
            : " Retry after quota resets.";

        return $"IMAGE_ERROR: Gemini image quota exhausted.{retrySuffix}";
    }

    private static string BuildDeferredQuotaResult(TimeSpan? retryDelay)
    {
        var retrySuffix = retryDelay.HasValue
            ? $" Retry after about {Math.Ceiling(retryDelay.Value.TotalSeconds)}s or when quota resets."
            : " Retry after quota resets.";

        return $"IMAGE_PENDING: Skipped because Gemini image quota was exhausted earlier in this run.{retrySuffix}";
    }

    private static string BuildQuotaConsoleMessage(GeminiImageApiException ex)
    {
        if (ex.RetryDelay.HasValue)
        {
            return $"Gemini image quota exhausted. Suggested retry in about {Math.Ceiling(ex.RetryDelay.Value.TotalSeconds)} seconds or after the quota window resets.";
        }

        return "Gemini image quota exhausted. Retry after the quota window resets.";
    }

    private static string BuildDeprecatedHuggingFaceModelResult()
    {
        return "IMAGE_ERROR: Selected Hugging Face image model is deprecated for the active provider. Use --image-model with a supported model.";
    }

    private static string BuildAIHordeKudosResult()
    {
        return "IMAGE_ERROR: AI Horde required upfront kudos for this request. Use a registered AI Horde key or another provider.";
    }

    private static string BuildAIHordeRateLimitResult()
    {
        return "IMAGE_ERROR: AI Horde rate limit reached. Retry later.";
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
