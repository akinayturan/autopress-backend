using System;

namespace EskipanoPromptGenerator;

internal static class Program
{
    private const string DefaultCsvFile = "promt_special.csv";
    private const string DefaultOutputDirectory = OutputLayout.DefaultFilesDirectoryName;
    private const string DefaultCombinedCsvFile = "prompts_publish_list.csv";
    private const string DefaultPromptTemplateFile = "prompt.txt";
    private const string DefaultArticlesOutputDirectory = OutputLayout.DefaultFilesDirectoryName;
    private const string DefaultPublishedListCsv = "prompts_publish_list.csv";

    private static async Task Main(string[] args)
    {
        DotEnvLoader.Load(".env");
        DotEnvLoader.Load(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".env")));

        if (args.Length > 0 && string.Equals(args[0], "generate-articles", StringComparison.OrdinalIgnoreCase))
        {
            var combinedCsvPath = ResolveInputPath(args.Length > 1 ? args[1] : DefaultPublishedListCsv);
            var articlesOutputDirectory = args.Length > 2 ? args[2] : DefaultArticlesOutputDirectory;
            var apiKey = ParseApiKey(args);
            var maxArticles = ParseMaxArticles(args);
            var modelName = ParseModel(args);
            var publishDateFilter = ParseOption(args, "--date");

            try
            {
                var articleWriter = new GeminiArticleWriterClient();
                var generatedCount = await articleWriter.GenerateArticlesFromPublishListAsync(combinedCsvPath, articlesOutputDirectory, apiKey, maxArticles, modelName, publishDateFilter);

                Console.WriteLine(generatedCount > 0
                    ? $"Completed. {generatedCount} articles were written to '{articlesOutputDirectory}'."
                    : "No records to process.");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            return;
        }

        if (args.Length > 0 && string.Equals(args[0], "generate-images", StringComparison.OrdinalIgnoreCase))
        {
            var combinedCsvPath = ResolveInputPath(args.Length > 1 ? args[1] : DefaultPublishedListCsv);
            var imagesOutputDirectory = args.Length > 2 ? args[2] : DefaultArticlesOutputDirectory;
            var maxImages = ParseMaxArticles(args);
            var publishDateFilter = ParseOption(args, "--date");
            var imageModelName = ParseOption(args, "--image-model");
            var imageProvider = ParseOption(args, "--image-provider");
            var aspectRatio = ParseOption(args, "--aspect-ratio");
            var apiKey = ResolveImageApiKey(args, imageProvider);
            var secondaryCredential = ResolveImageSecondaryCredential(args, imageProvider);

            try
            {
                var imageGenerator = new GeminiImageBatchClient();
                var generatedCount = await imageGenerator.GenerateImagesFromPublishListAsync(combinedCsvPath, imagesOutputDirectory, apiKey, maxImages, publishDateFilter, imageModelName, imageProvider, secondaryCredential, aspectRatio);

                Console.WriteLine(generatedCount > 0
                    ? $"Completed. {generatedCount} images were written to '{imagesOutputDirectory}'."
                    : "No records to process.");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            return;
        }

        if (args.Length > 0 && string.Equals(args[0], "publish-wordpress", StringComparison.OrdinalIgnoreCase))
        {
            var combinedCsvPath = ResolveInputPath(args.Length > 1 ? args[1] : DefaultPublishedListCsv);
            var articlesOutputDirectory = args.Length > 2 ? args[2] : DefaultArticlesOutputDirectory;
            var options = BuildWordPressOptions(args);

            try
            {
                var publisher = new WordPressPublisherClient();
                var publishedCount = await publisher.PublishAsync(combinedCsvPath, articlesOutputDirectory, options);

                Console.WriteLine(publishedCount > 0
                    ? $"Completed. {publishedCount} records were processed for WordPress."
                    : "No records to process.");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            return;
        }

        if (args.Length > 0 && string.Equals(args[0], "publish-pinterest", StringComparison.OrdinalIgnoreCase))
        {
            var combinedCsvPath = ResolveInputPath(args.Length > 1 ? args[1] : DefaultPublishedListCsv);
            var articlesOutputDirectory = args.Length > 2 ? args[2] : DefaultArticlesOutputDirectory;
            var options = BuildPinterestOptions(args);

            try
            {
                var publisher = new PinterestPublisherClient();
                var publishedCount = await publisher.PublishAsync(combinedCsvPath, articlesOutputDirectory, options);

                Console.WriteLine(publishedCount > 0
                    ? $"Completed. {publishedCount} records were processed for Pinterest."
                    : "No records to process.");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            return;
        }

        if (args.Length > 0 && string.Equals(args[0], "publish-pinterest-manual", StringComparison.OrdinalIgnoreCase))
        {
            var combinedCsvPath = ResolveInputPath(args.Length > 1 ? args[1] : DefaultPublishedListCsv);
            var articlesOutputDirectory = args.Length > 2 ? args[2] : DefaultArticlesOutputDirectory;
            var options = BuildPinterestManualOptions(args);

            try
            {
                var exporter = new PinterestManualExportClient();
                var exportedCount = await exporter.ExportAsync(combinedCsvPath, articlesOutputDirectory, options);

                Console.WriteLine(exportedCount > 0
                    ? $"Completed. {exportedCount} records were prepared for manual Pinterest publishing."
                    : "No records to process.");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            return;
        }

        if (args.Length > 0 && string.Equals(args[0], "publish-twitter", StringComparison.OrdinalIgnoreCase))
        {
            var combinedCsvPath = ResolveInputPath(args.Length > 1 ? args[1] : DefaultPublishedListCsv);
            var articlesOutputDirectory = args.Length > 2 ? args[2] : DefaultArticlesOutputDirectory;
            var options = BuildTwitterOptions(args);

            try
            {
                var publisher = new TwitterPublisherClient();
                var publishedCount = await publisher.PublishAsync(combinedCsvPath, articlesOutputDirectory, options);

                Console.WriteLine(publishedCount > 0
                    ? $"Completed. {publishedCount} records were processed for Twitter."
                    : "No records to process.");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            return;
        }

        if (args.Length > 0 && string.Equals(args[0], "publish-instagram", StringComparison.OrdinalIgnoreCase))
        {
            var combinedCsvPath = ResolveInputPath(args.Length > 1 ? args[1] : DefaultPublishedListCsv);
            var articlesOutputDirectory = args.Length > 2 ? args[2] : DefaultArticlesOutputDirectory;
            var options = BuildInstagramOptions(args);

            try
            {
                var publisher = new InstagramPublisherClient();
                var publishedCount = await publisher.PublishAsync(combinedCsvPath, articlesOutputDirectory, options);

                Console.WriteLine(publishedCount > 0
                    ? $"Completed. {publishedCount} records were processed for Instagram."
                    : "No records to process.");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            return;
        }

        var csvPath = args.Length > 0 ? args[0] : DefaultCsvFile;
        var promptsOutputDirectory = args.Length > 1 ? args[1] : DefaultOutputDirectory;
        var combinedCsvFile = args.Length > 2 && !string.IsNullOrWhiteSpace(args[2]) ? args[2] : DefaultCombinedCsvFile;
        var promptTemplateFile = ResolveInputPath(args.Length > 3 ? args[3] : DefaultPromptTemplateFile);
        var resolvedCsvPath = ResolveInputPath(csvPath);

        try
        {
            var client = new PromptGeneratorClient();
            var generatedCount = client.GenerateFromCsv(resolvedCsvPath, promptsOutputDirectory, combinedCsvFile, promptTemplateFile);

            Console.WriteLine(generatedCount > 0
                ? $"Completed. {generatedCount} files were written to '{promptsOutputDirectory}'."
                : "No records to process.");
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
    }

    private static string ResolveInputPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        if (Path.IsPathRooted(path))
        {
            return path;
        }

        var candidatePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Path.GetFullPath(path),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, path)),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", path)),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", path)),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", path)),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", path)),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", TrimProjectFolderPrefix(path))),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", TrimProjectFolderPrefix(path))),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", TrimProjectFolderPrefix(path))),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", TrimProjectFolderPrefix(path))),
            Path.GetFullPath(TrimProjectFolderPrefix(path)),
            Path.GetFullPath(TrimAlternateRootPath(path))
        };

        if (Directory.Exists(path))
        {
            candidatePaths.Add(Path.GetFullPath(Path.Combine(path, "prompts_publish_list.csv")));
        }

        foreach (var candidate in candidatePaths)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return Path.GetFullPath(path);
    }

    private static string TrimProjectFolderPrefix(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        var normalized = path.Replace('\\', '/');
        const string prefix = "src/iprompt-backend/";
        const string srcPrefix = "src/";

        if (normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return normalized[prefix.Length..].Replace('/', Path.DirectorySeparatorChar);
        }

        if (normalized.StartsWith(srcPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return normalized[srcPrefix.Length..].Replace('/', Path.DirectorySeparatorChar);
        }

        return path;
    }

    private static string TrimAlternateRootPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        var normalized = path.Replace('\\', '/');
        const string rootPrefix = "src/iprompt-backend/";

        if (normalized.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return normalized[rootPrefix.Length..].Replace('/', Path.DirectorySeparatorChar);
        }

        return path;
    }

    private static int? ParseMaxArticles(string[] args)
    {
        for (var i = 1; i < args.Length; i++)
        {
            var arg = args[i];
            if (string.Equals(arg, "--max", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length && int.TryParse(args[i + 1], out var parsedMax) && parsedMax > 0)
            {
                return parsedMax;
            }

            if (arg.StartsWith("--max=", StringComparison.OrdinalIgnoreCase) && int.TryParse(arg.AsSpan("--max=".Length).ToString(), out var maxInline) && maxInline > 0)
            {
                return maxInline;
            }

            if ((string.Equals(arg, "-m", StringComparison.OrdinalIgnoreCase) || string.Equals(arg, "/m", StringComparison.OrdinalIgnoreCase)) &&
                i + 1 < args.Length &&
                int.TryParse(args[i + 1], out var parsedShortMax) &&
                parsedShortMax > 0)
            {
                return parsedShortMax;
            }
        }

        return null;
    }

    private static string? ResolveImageApiKey(string[] args, string? imageProvider)
    {
        var normalizedProvider = string.IsNullOrWhiteSpace(imageProvider)
            ? "gemini"
            : imageProvider.Trim().ToLowerInvariant();

        if (normalizedProvider is "huggingface" or "hf")
        {
            return ParseOption(args, "--hf-token") ??
                   ParseOption(args, "--api-key") ??
                   Environment.GetEnvironmentVariable("HF_TOKEN") ??
                   Environment.GetEnvironmentVariable("HUGGINGFACE_API_KEY");
        }

        if (normalizedProvider is "bfl" or "black-forest-labs" or "flux")
        {
            return ParseOption(args, "--bfl-api-key") ??
                   ParseOption(args, "--api-key") ??
                   Environment.GetEnvironmentVariable("BFL_API_KEY");
        }

        if (normalizedProvider is "cloudflare" or "workers-ai" or "cf")
        {
            return ParseOption(args, "--cf-api-token") ??
                   ParseOption(args, "--api-key") ??
                   Environment.GetEnvironmentVariable("CLOUDFLARE_API_TOKEN");
        }

        if (normalizedProvider is "aihorde" or "ai-horde" or "horde")
        {
            return ParseOption(args, "--aihorde-api-key") ??
                   ParseOption(args, "--api-key") ??
                   Environment.GetEnvironmentVariable("AI_HORDE_API_KEY") ??
                   Environment.GetEnvironmentVariable("AIHORDE_API_KEY") ??
                   "0000000000";
        }

        return ParseApiKey(args);
    }

    private static string? ResolveImageSecondaryCredential(string[] args, string? imageProvider)
    {
        var normalizedProvider = string.IsNullOrWhiteSpace(imageProvider)
            ? "gemini"
            : imageProvider.Trim().ToLowerInvariant();

        if (normalizedProvider is "cloudflare" or "workers-ai" or "cf")
        {
            return ParseOption(args, "--cf-account-id") ??
                   Environment.GetEnvironmentVariable("CLOUDFLARE_ACCOUNT_ID");
        }

        return null;
    }

    private static string? ParseApiKey(string[] args)
    {
        var envApiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (!string.IsNullOrWhiteSpace(envApiKey))
        {
            return envApiKey;
        }

        for (var i = 1; i < args.Length; i++)
        {
            var arg = args[i];
            if (string.Equals(arg, "--api-key", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                return args[i + 1];
            }

            if (arg.StartsWith("--api-key=", StringComparison.OrdinalIgnoreCase))
            {
                return arg["--api-key=".Length..];
            }

            if (string.Equals(arg, "-k", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                return args[i + 1];
            }
        }

        return null;
    }

    private static string? ParseModel(string[] args)
    {
        for (var i = 1; i < args.Length; i++)
        {
            var arg = args[i];
            if (string.Equals(arg, "--model", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                return args[i + 1];
            }

            if (arg.StartsWith("--model=", StringComparison.OrdinalIgnoreCase))
            {
                return arg["--model=".Length..];
            }
        }

        return null;
    }

    private static WordPressPublishOptions BuildWordPressOptions(string[] args)
    {
        return new WordPressPublishOptions
        {
            BaseUrl = ParseOption(args, "--base-url") ?? Environment.GetEnvironmentVariable("WP_BASE_URL") ?? string.Empty,
            Username = ParseOption(args, "--username") ?? Environment.GetEnvironmentVariable("WP_USERNAME") ?? string.Empty,
            ApplicationPassword = ParseOption(args, "--app-password") ?? Environment.GetEnvironmentVariable("WP_APP_PASSWORD") ?? string.Empty,
            Status = ParseOption(args, "--status") ?? Environment.GetEnvironmentVariable("WP_DEFAULT_STATUS") ?? "future",
            MaxCount = ParseMaxArticles(args),
            DryRun = HasFlag(args, "--dry-run"),
            Republish = HasFlag(args, "--republish"),
            CreateMissingCategories = !string.Equals(ParseOption(args, "--category-mode"), "match-only", StringComparison.OrdinalIgnoreCase),
            AuthorId = ParseNullableInt(ParseOption(args, "--author-id") ?? Environment.GetEnvironmentVariable("WP_AUTHOR_ID")),
            PublishDateFilter = ParseOption(args, "--date"),
            ArticleFileFilter = ParseOption(args, "--article-file"),
            CategoryMap = ParseCategoryMap(Environment.GetEnvironmentVariable("WP_CATEGORY_MAP"))
        };
    }

    private static PinterestPublishOptions BuildPinterestOptions(string[] args)
    {
        return new PinterestPublishOptions
        {
            AccessToken = ParseOption(args, "--access-token") ?? Environment.GetEnvironmentVariable("PINTEREST_ACCESS_TOKEN") ?? string.Empty,
            DefaultBoardId = ParseOption(args, "--board-id") ?? Environment.GetEnvironmentVariable("PINTEREST_DEFAULT_BOARD_ID") ?? string.Empty,
            Username = ParseOption(args, "--pinterest-username") ?? Environment.GetEnvironmentVariable("PINTEREST_USERNAME") ?? string.Empty,
            LinkBaseUrl = ParseOption(args, "--link-base-url") ?? Environment.GetEnvironmentVariable("PINTEREST_LINK_BASE_URL") ?? string.Empty,
            MaxCount = ParseMaxArticles(args),
            DryRun = HasFlag(args, "--dry-run"),
            Republish = HasFlag(args, "--republish"),
            PublishDateFilter = ParseOption(args, "--date"),
            ArticleFileFilter = ParseOption(args, "--article-file"),
            RequireDailyBatchValidation = !string.Equals(ParseOption(args, "--daily-batch-check"), "off", StringComparison.OrdinalIgnoreCase),
            RequiredDailyCount = ParseNullableInt(ParseOption(args, "--required-daily-count") ?? Environment.GetEnvironmentVariable("PINTEREST_REQUIRED_DAILY_COUNT")),
            BoardMap = ParseCategoryMap(Environment.GetEnvironmentVariable("PINTEREST_BOARD_MAP")),
            BoardSectionMap = ParseCategoryMap(Environment.GetEnvironmentVariable("PINTEREST_BOARD_SECTION_MAP"))
        };
    }

    private static PinterestManualExportOptions BuildPinterestManualOptions(string[] args)
    {
        var defaultEnglishBoardMap = GetDefaultEnglishBoardMap();
        var configuredManualBoardMap = ParseCategoryMap(Environment.GetEnvironmentVariable("PINTEREST_MANUAL_BOARD_MAP"));
        var configuredBoardMap = configuredManualBoardMap.Count > 0
            ? configuredManualBoardMap
            : ParseCategoryMap(Environment.GetEnvironmentVariable("PINTEREST_BOARD_MAP"));
        var mergedBoardMap = new Dictionary<string, string>(defaultEnglishBoardMap, StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in configuredBoardMap)
        {
            // Manual CSV expects a board label, not a board id.
            mergedBoardMap[key] = LooksLikeBoardId(value) && defaultEnglishBoardMap.TryGetValue(key, out var fallbackLabel)
                ? fallbackLabel
                : value;
        }

        return new PinterestManualExportOptions
        {
            LinkBaseUrl = ParseOption(args, "--link-base-url") ?? Environment.GetEnvironmentVariable("PINTEREST_LINK_BASE_URL") ?? Environment.GetEnvironmentVariable("WP_BASE_URL") ?? string.Empty,
            DefaultBoardLabel = ParseOption(args, "--board") ?? Environment.GetEnvironmentVariable("PINTEREST_DEFAULT_BOARD_ID") ?? "General",
            MaxCount = ParseMaxArticles(args),
            PublishDateFilter = ParseOption(args, "--date"),
            ArticleFileFilter = ParseOption(args, "--article-file"),
            BoardMap = mergedBoardMap
        };
    }

    private static TwitterPublishOptions BuildTwitterOptions(string[] args)
    {
        return new TwitterPublishOptions
        {
            BearerToken = ParseOption(args, "--bearer-token") ?? Environment.GetEnvironmentVariable("X_BEARER_TOKEN") ?? string.Empty,
            ApiKey = ParseOption(args, "--api-key") ?? Environment.GetEnvironmentVariable("X_API_KEY") ?? string.Empty,
            ApiSecret = ParseOption(args, "--api-secret") ?? Environment.GetEnvironmentVariable("X_API_SECRET") ?? string.Empty,
            AccessToken = ParseOption(args, "--access-token") ?? Environment.GetEnvironmentVariable("X_ACCESS_TOKEN") ?? string.Empty,
            AccessTokenSecret = ParseOption(args, "--access-token-secret") ?? Environment.GetEnvironmentVariable("X_ACCESS_TOKEN_SECRET") ?? string.Empty,
            Username = ParseOption(args, "--twitter-username") ?? Environment.GetEnvironmentVariable("X_USERNAME") ?? string.Empty,
            LinkBaseUrl = ParseOption(args, "--link-base-url") ?? Environment.GetEnvironmentVariable("X_LINK_BASE_URL") ?? string.Empty,
            AppendLinkMode = ParseOption(args, "--append-link") ?? Environment.GetEnvironmentVariable("X_APPEND_LINK_MODE") ?? "none",
            MaxCount = ParseMaxArticles(args),
            DryRun = HasFlag(args, "--dry-run"),
            Republish = HasFlag(args, "--republish"),
            PublishDateFilter = ParseOption(args, "--date"),
            ArticleFileFilter = ParseOption(args, "--article-file")
        };
    }

    private static InstagramPublishOptions BuildInstagramOptions(string[] args)
    {
        return new InstagramPublishOptions
        {
            InstagramUserId = ParseOption(args, "--instagram-user-id") ?? Environment.GetEnvironmentVariable("INSTAGRAM_USER_ID") ?? string.Empty,
            AccessToken = ParseOption(args, "--access-token") ?? Environment.GetEnvironmentVariable("INSTAGRAM_ACCESS_TOKEN") ?? string.Empty,
            Username = ParseOption(args, "--instagram-username") ?? Environment.GetEnvironmentVariable("INSTAGRAM_USERNAME") ?? string.Empty,
            LinkBaseUrl = ParseOption(args, "--link-base-url") ?? Environment.GetEnvironmentVariable("INSTAGRAM_LINK_BASE_URL") ?? string.Empty,
            ImageBaseUrl = ParseOption(args, "--image-base-url") ?? Environment.GetEnvironmentVariable("INSTAGRAM_IMAGE_BASE_URL") ?? string.Empty,
            MaxCount = ParseMaxArticles(args),
            DryRun = HasFlag(args, "--dry-run"),
            Republish = HasFlag(args, "--republish"),
            PublishDateFilter = ParseOption(args, "--date"),
            ArticleFileFilter = ParseOption(args, "--article-file")
        };
    }

    private static bool HasFlag(string[] args, string flag)
    {
        return args.Any(arg => string.Equals(arg, flag, StringComparison.OrdinalIgnoreCase));
    }

    private static string? ParseOption(string[] args, string optionName)
    {
        for (var i = 1; i < args.Length; i++)
        {
            var arg = args[i];
            if (string.Equals(arg, optionName, StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                return args[i + 1];
            }

            if (arg.StartsWith(optionName + "=", StringComparison.OrdinalIgnoreCase))
            {
                return arg[(optionName.Length + 1)..];
            }
        }

        return null;
    }

    private static int? ParseNullableInt(string? value)
    {
        return int.TryParse(value, out var parsed) && parsed > 0 ? parsed : null;
    }

    private static Dictionary<string, string> ParseCategoryMap(string? rawValue)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return map;
        }

        var entries = rawValue.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var entry in entries)
        {
            var separatorIndex = entry.IndexOf('=');
            if (separatorIndex <= 0 || separatorIndex >= entry.Length - 1)
            {
                continue;
            }

            var key = entry[..separatorIndex].Trim();
            var value = entry[(separatorIndex + 1)..].Trim();
            if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(value))
            {
                map[key] = value;
            }
        }

        return map;
    }

    private static Dictionary<string, string> GetDefaultEnglishBoardMap()
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Zamanın İzinde"] = "Traces of Time",
            ["Teknoloji Mirası"] = "Technology Heritage",
            ["Obje Hikayeleri"] = "Object Stories",
            ["Mahalle Kültürü"] = "Neighborhood Culture",
            ["Damak Hafızası"] = "Taste Memory"
        };
    }

    private static bool LooksLikeBoardId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var normalized = value.Trim();
        return normalized.All(char.IsDigit);
    }
}
