using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;

namespace EskipanoPromptGenerator;

public sealed class GeminiArticleWriterClient
{
    private const string DefaultModelName = "gemini-flash-latest";
    private static readonly string[] DefaultFallbackModels =
    {
        "gemini-flash-latest",
        "gemini-1.5-flash",
        "gemini-1.5-pro"
    };
    private const int MaxRetryAttempts = 3;
    private const int BaseDelayMilliseconds = 1200;

    public async Task<int> GenerateArticlesFromPublishListAsync(string publishListCsvPath, string outputDirectory, string? apiKey, int? maxArticleCount = null, string? modelName = null, string? publishDateFilter = null)
    {
        if (string.IsNullOrWhiteSpace(publishListCsvPath))
        {
            throw new ArgumentException("Publish list CSV path cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(outputDirectory))
        {
            throw new ArgumentException("Output directory name cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new ArgumentException("GEMINI_API_KEY was not found. Pass it as an argument or set it as an environment variable.");
        }

        var resolvedCsv = ResolveCsvPath(publishListCsvPath)
            ?? throw new FileNotFoundException($"Publish list file was not found: {publishListCsvPath}");

        var document = PublishListCsvDocument.Load(resolvedCsv);
        document.EnsureColumn("Article_File");
        document.EnsureColumn("Image_File");
        document.EnsureColumn("Publish_Result");
        var rows = ReadPublishRows(document, csvDirectory: Path.GetDirectoryName(resolvedCsv) ?? Directory.GetCurrentDirectory());
        if (rows.Count == 0)
        {
            return 0;
        }

        var modelsToTry = BuildModelSequence(modelName);
        var csvDirectory = Path.GetDirectoryName(resolvedCsv) ?? Directory.GetCurrentDirectory();
        var finalOutputDirectory = OutputLayout.ResolveOutputDirectoryFromPublishList(resolvedCsv, outputDirectory);
        Directory.CreateDirectory(finalOutputDirectory);

        using var httpClient = new HttpClient();
        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(2));

        var orderedRows = rows
            .OrderBy(x => x.PublishDate)
            .ThenBy(x => x.SourceIndex)
            .ToList();

        Console.WriteLine($"Publish list loaded: {rows.Count} records");

        var normalizedDateFilter = NormalizeDateFilter(publishDateFilter);
        if (!string.IsNullOrWhiteSpace(normalizedDateFilter))
        {
            orderedRows = orderedRows
                .Where(row => string.Equals(ParseDateFolder(row.PublishDate), normalizedDateFilter, StringComparison.Ordinal))
                .ToList();
            Console.WriteLine($"Date filter: {normalizedDateFilter}");
        }

        if (maxArticleCount.HasValue)
        {
            orderedRows = orderedRows.Take(maxArticleCount.Value).ToList();
        }

        Console.WriteLine($"Records to process: {orderedRows.Count}");
        if (orderedRows.Count > 0)
        {
            var firstDate = ParseDateFolder(orderedRows.First().PublishDate) ?? "unknown";
            var lastDate = ParseDateFolder(orderedRows.Last().PublishDate) ?? "unknown";
            Console.WriteLine($"Date range: {firstDate} - {lastDate}");
            Console.WriteLine($"Output directory: {finalOutputDirectory}");
        }

        var dateCounters = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var totalGenerated = 0;
        var totalFailed = 0;
        var current = 0;

        foreach (var row in orderedRows)
        {
            current++;
            Console.WriteLine($"[{current}/{orderedRows.Count}] Processing: Date={row.PublishDate} | Category={row.Category} | Topic={row.Topic}");

            try
            {
                var content = await GenerateContentAsync(httpClient, cts.Token, row.Topic, row.Prompt, apiKey, modelsToTry).ConfigureAwait(false);

                var dateFolder = ParseDateFolder(row.PublishDate) ?? "unknown";
                var datePath = Path.Combine(finalOutputDirectory, dateFolder);
                Directory.CreateDirectory(datePath);

                if (!dateCounters.TryGetValue(dateFolder, out var index))
                {
                    index = 0;
                }

                var filePath = Path.Combine(datePath, OutputLayout.BuildArticleFileName(index + 1));
                await File.WriteAllTextAsync(filePath, content ?? string.Empty, Encoding.UTF8, cts.Token).ConfigureAwait(false);

                dateCounters[dateFolder] = index + 1;
                row.CsvRow.SetValue(document, "Article_File", Path.GetRelativePath(csvDirectory, filePath));
                row.CsvRow.SetValue(document, "Publish_Result", "ARTICLE_READY");
                totalGenerated++;
                Console.WriteLine($" -> Done: {filePath}");
            }
            catch (Exception ex)
            {
                totalFailed++;
                row.CsvRow.SetValue(document, "Publish_Result", $"ARTICLE_ERROR: {ex.Message}");
                Console.WriteLine($" -> Error: {row.PublishDate} | {row.Category} | {row.Topic}");
                Console.WriteLine($" -> {ex.Message}");
            }
        }

        document.Save();

        if (totalFailed > 0)
        {
            Console.WriteLine($"Process completed. Successful: {totalGenerated}, Failed: {totalFailed}");
        }
        else
        {
            Console.WriteLine($"Process completed. Total successful: {totalGenerated}. Files were written to '{finalOutputDirectory}'.");
        }

        return totalGenerated;
    }

    private static async Task<string> GenerateContentAsync(HttpClient httpClient, CancellationToken token, string konu, string yazdirmaPromptu, string apiKey, IReadOnlyList<string> modelsToTry)
    {
        var lastFailure = "Bilinmeyen hata";
        var lastStatus = HttpStatusCode.BadRequest;
        foreach (var model in modelsToTry)
        {
            try
            {
                return await GenerateContentWithRetryAsync(httpClient, token, konu, yazdirmaPromptu, apiKey, model).ConfigureAwait(false);
            }
            catch (GeminiApiException ex) when (ex.IsRetryableForFallback && model != modelsToTry[^1])
            {
                lastFailure = ex.Message;
                lastStatus = ex.StatusCode;
                Console.WriteLine($"Temporary/unsupported response for model '{model}': {(int)ex.StatusCode}. Trying fallback...");
            }
            catch (GeminiApiException)
            {
                throw;
            }
        }

        throw new InvalidOperationException($"Gemini API failed for all model attempts. Last status: {(int)lastStatus} - {lastFailure}");
    }

    private static async Task<string> GenerateContentWithRetryAsync(HttpClient httpClient, CancellationToken token, string konu, string yazdirmaPromptu, string apiKey, string modelName)
    {
        var model = modelName.Trim();
        var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent";
        var enforcedPrompt = $"SİSTEM TALİMATI: Sen bir içerik yazarıyın. Aşağıda sana bir 'GÖREV' ve bu görevi nasıl yapacağını anlatan bir 'FORMAT' veriyorum.\n\n" +
            "1. GÖREV: Sadece ve sadece şu konuyu yaz: " + konu + "\n\n" +
            "2. KURALLAR VE FORMAT: Aşağıdaki şablona harfiyen uy, şablonun kendisi hakkında konuşma, doğrudan makaleyi üret:\n\n" +
            $"{yazdirmaPromptu}";

        var requestBody = new Dictionary<string, object>
        {
            {
                "contents", new[]
                {
                    new Dictionary<string, object>
                    {
                        {
                            "parts", new[]
                            {
                                new Dictionary<string, string>
                                {
                                    { "text", enforcedPrompt }
                                }
                            }
                        }
                    }
                }
            },
            {
                    "generationConfig", new Dictionary<string, object>
                {
                    { "temperature", 0.3 },
                    { "maxOutputTokens", 12000 }
                }
            }
        };

        var payload = JsonSerializer.Serialize(requestBody);
        for (var attempt = 0; attempt < MaxRetryAttempts; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Add("X-goog-api-key", apiKey);
            request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

            using var responseMessage = await httpClient.SendAsync(request, token).ConfigureAwait(false);
            var responseBody = await responseMessage.Content.ReadAsStringAsync(token).ConfigureAwait(false);

            if (responseMessage.IsSuccessStatusCode)
            {
                using var json = JsonDocument.Parse(responseBody);
                var root = json.RootElement;

                if (!root.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
                {
                    throw new InvalidOperationException($"Gemini API returned an unexpected response: {responseBody}");
                }

                var firstCandidate = candidates[0];
                if (!firstCandidate.TryGetProperty("content", out var contentElement) ||
                    !contentElement.TryGetProperty("parts", out var partsElement) ||
                    partsElement.GetArrayLength() == 0)
                {
                    throw new InvalidOperationException($"Gemini API response format is invalid: {responseBody}");
                }

                var firstPart = partsElement[0];
                if (!firstPart.TryGetProperty("text", out var textElement))
                {
                    throw new InvalidOperationException($"Gemini API text field was not found: {responseBody}");
                }

                return textElement.GetString() ?? string.Empty;
            }

            var statusCode = responseMessage.StatusCode;
            var isTransient = statusCode == HttpStatusCode.TooManyRequests ||
                              statusCode == HttpStatusCode.InternalServerError ||
                              statusCode == HttpStatusCode.BadGateway ||
                              statusCode == HttpStatusCode.ServiceUnavailable ||
                              statusCode == HttpStatusCode.GatewayTimeout;
            var isModelUnavailable = statusCode == HttpStatusCode.NotFound;
            var isRetriableForFallback = isTransient || isModelUnavailable;

            if (isModelUnavailable)
            {
                throw new GeminiApiException(statusCode, responseBody, $"Model '{model}' was not found or is not supported: {responseBody}", true);
            }

            if (!isTransient || attempt == MaxRetryAttempts - 1)
            {
                throw new GeminiApiException(statusCode, responseBody, $"API error for model '{model}': {statusCode} - {responseBody}", isRetriableForFallback);
            }

            var delay = GetRetryDelayMilliseconds(attempt, responseMessage.Headers.RetryAfter);
            await Task.Delay(delay, token).ConfigureAwait(false);
        }

        throw new InvalidOperationException("Gemini API could not be reached after retries.");
    }

    private static int GetRetryDelayMilliseconds(int attempt, System.Net.Http.Headers.RetryConditionHeaderValue? retryAfter)
    {
        if (retryAfter != null)
        {
            if (retryAfter.Delta.HasValue)
            {
                return (int)Math.Max(retryAfter.Delta.Value.TotalMilliseconds, BaseDelayMilliseconds);
            }

            if (retryAfter.Date.HasValue)
            {
                var now = DateTimeOffset.UtcNow;
                if (retryAfter.Date.Value > now)
                {
                    var wait = retryAfter.Date.Value - now;
                    return (int)Math.Max(wait.TotalMilliseconds, BaseDelayMilliseconds);
                }
            }
        }

        return BaseDelayMilliseconds * (1 << attempt);
    }

    private static IReadOnlyList<string> BuildModelSequence(string? modelName)
    {
        var models = new List<string>();
        void AddModel(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            var normalized = value.Trim();
            if (!models.Contains(normalized, StringComparer.OrdinalIgnoreCase))
            {
                models.Add(normalized);
            }
        }

        AddModel(modelName);
        foreach (var fallback in DefaultFallbackModels)
        {
            AddModel(fallback);
        }

        if (models.Count == 0)
        {
            models.Add(DefaultModelName);
        }

        return models;
    }

    private static List<PublishRow> ReadPublishRows(PublishListCsvDocument document, string csvDirectory)
    {
        var rows = new List<PublishRow>();
        if (document.Headers.Count == 0)
        {
            return rows;
        }

        var header = document.Headers.ToList();
        var hasHeader = IsLikelyPublishHeader(header);
        var columnMap = hasHeader ? ResolvePublishColumnMap(header) : null;

        foreach (var record in document.Rows)
        {
            var parts = record.Values.ToList();
            var (rawDate, kategori, konu, promptOrPromptFile) = columnMap != null ? MapByHeader(parts, columnMap) : InferByPosition(parts);
            var promptFile = record.GetValue(document, "Prompt_File", "PromptFile");
            var prompt = ResolvePromptContent(promptFile, promptOrPromptFile, csvDirectory);

            if (string.IsNullOrWhiteSpace(rawDate) || string.IsNullOrWhiteSpace(prompt))
            {
                continue;
            }

            rows.Add(new PublishRow
            {
                PublishDate = rawDate,
                Category = kategori,
                Topic = konu,
                Prompt = prompt,
                SourceIndex = record.RowIndex,
                CsvRow = record
            });
        }

        return rows;
    }

    private static bool IsLikelyPublishHeader(List<string> header)
    {
        return header.Count >= 2 && header.Any(h => NormalizeHeader(h).Contains("yayintarihi")) && header.Any(h => NormalizeHeader(h).Contains("konubasligi"));
    }

    private static int FindHeaderIndex(List<string> header, params string[] candidateKeys)
    {
        for (var i = 0; i < header.Count; i++)
        {
            var normalized = NormalizeHeader(header[i]);
            if (candidateKeys.Any(k => normalized.Equals(k, StringComparison.OrdinalIgnoreCase)))
            {
                return i;
            }
        }

        return -1;
    }

    private static Dictionary<string, int> ResolvePublishColumnMap(List<string> header)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        var dateIndex = FindHeaderIndex(header,
            "yayintarihi",
            "publicationdate",
            "publication_date",
            "date",
            "publishdate");

        var categoryIndex = FindHeaderIndex(header,
            "kategori",
            "category",
            "kategori");

        var topicIndex = FindHeaderIndex(header,
            "konubasligi",
            "topik",
            "topic",
            "subject");

        var promptIndex = FindHeaderIndex(header,
            "promptfile",
            "prompt_file",
            "yazdirmapromptu",
            "prompt",
            "prompttext",
            "articleprompt",
            "contentprompt");

        if (dateIndex >= 0)
        {
            map["date"] = dateIndex;
        }

        if (categoryIndex >= 0)
        {
            map["category"] = categoryIndex;
        }

        if (topicIndex >= 0)
        {
            map["topic"] = topicIndex;
        }

        if (promptIndex >= 0)
        {
            map["prompt"] = promptIndex;
        }

        return map;
    }

    private static (string rawDate, string category, string topic, string prompt) MapByHeader(List<string> parts, Dictionary<string, int> columnMap)
    {
        var rawDate = GetValue(parts, columnMap.GetValueOrDefault("date", 0));
        var category = GetValue(parts, columnMap.GetValueOrDefault("category", 1));
        var topic = GetValue(parts, columnMap.GetValueOrDefault("topic", 2));
        var prompt = GetValue(parts, columnMap.GetValueOrDefault("prompt", 3));

        if (string.IsNullOrWhiteSpace(rawDate) || !TryParsePublishDate(rawDate))
        {
            var inferred = InferByPosition(parts);
            return inferred;
        }

        return (rawDate, category, topic, prompt);
    }

    private static (string rawDate, string category, string topic, string prompt) InferByPosition(List<string> parts)
    {
        var candidateDateIndexes = new[] { 0, 1, 2, 3 };
        int dateIndex = -1;
        foreach (var index in candidateDateIndexes)
        {
            var candidate = GetValue(parts, index);
            if (!string.IsNullOrWhiteSpace(candidate) && TryParsePublishDate(candidate))
            {
                dateIndex = index;
                break;
            }
        }

        return dateIndex switch
        {
            0 => (GetValue(parts, 0), GetValue(parts, 1), GetValue(parts, 2), GetValue(parts, 3)),
            1 => (GetValue(parts, 1), GetValue(parts, 0), GetValue(parts, 2), GetValue(parts, 3)),
            2 => (GetValue(parts, 2), GetValue(parts, 0), GetValue(parts, 1), GetValue(parts, 3)),
            3 => (GetValue(parts, 3), GetValue(parts, 0), GetValue(parts, 1), GetValue(parts, 2)),
            _ => (GetValue(parts, 0), GetValue(parts, 1), GetValue(parts, 2), GetValue(parts, 3))
        };
    }

    private static bool TryParsePublishDate(string value)
    {
        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out _) ||
               DateTime.TryParseExact(value, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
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

    private static string NormalizeHeader(string header) => PublishListCsvDocument.NormalizeHeader(header);

    private static string GetValue(List<string> parts, int index)
    {
        if (index < 0 || index >= parts.Count)
        {
            return string.Empty;
        }

        return parts[index].Trim();
    }

    private static string ResolvePromptContent(string? promptFile, string inlinePrompt, string csvDirectory)
    {
        if (!string.IsNullOrWhiteSpace(promptFile))
        {
            var fullPath = Path.IsPathRooted(promptFile)
                ? promptFile
                : Path.GetFullPath(Path.Combine(csvDirectory, promptFile));

            if (File.Exists(fullPath))
            {
                return File.ReadAllText(fullPath, Encoding.UTF8);
            }
        }

        return inlinePrompt;
    }

    private static string? ParseDateFolder(string publishDate)
    {
        if (DateTime.TryParseExact(publishDate, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return parsedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (DateTime.TryParseExact(publishDate, new[] { "yyyy-MM-dd", "yyyy/MM/dd", "dd.MM.yyyy", "dd/MM/yyyy" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDate))
        {
            return parsedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (DateTime.TryParse(publishDate, out parsedDate))
        {
            return parsedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return null;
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

    private sealed class PublishRow
    {
        public string PublishDate { get; set; } = "";
        public string Category { get; set; } = "";
        public string Topic { get; set; } = "";
        public string Prompt { get; set; } = "";
        public int SourceIndex { get; set; }
        public PublishListCsvRow CsvRow { get; set; } = null!;
    }

    private sealed class GeminiApiException : Exception
    {
        public GeminiApiException(HttpStatusCode statusCode, string responseBody, string message, bool isRetryableForFallback)
            : base(message)
        {
            StatusCode = statusCode;
            ResponseBody = responseBody;
            IsRetryableForFallback = isRetryableForFallback;
        }

        public HttpStatusCode StatusCode { get; }
        public string ResponseBody { get; }
        public bool IsRetryableForFallback { get; }
    }
}
