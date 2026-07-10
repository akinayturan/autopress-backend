using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace EskipanoPromptGenerator;

public sealed class PinterestPublisherClient
{
    private const string SocialOutputFileName = "prompts_publish_social.csv";
    private const string WordPressOutputFileName = "prompts_publish_wp.csv";

    public async Task<int> PublishAsync(string publishListCsvPath, string articlesDirectory, PinterestPublishOptions options)
    {
        if (string.IsNullOrWhiteSpace(publishListCsvPath))
        {
            throw new ArgumentException("Publish list CSV path cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(articlesDirectory))
        {
            throw new ArgumentException("Articles directory cannot be empty.");
        }

        options.Validate();

        var document = PublishListCsvDocument.Load(publishListCsvPath);
        document.EnsureColumn("Article_File");
        document.EnsureColumn("Image_File");
        document.EnsureColumn("Wp_Post_Id");
        document.EnsureColumn("Wp_Post_Url");
        document.EnsureColumn("Slug");

        var csvDirectory = Path.GetDirectoryName(Path.GetFullPath(publishListCsvPath)) ?? Directory.GetCurrentDirectory();
        var socialOutputPath = Path.Combine(csvDirectory, SocialOutputFileName);
        var socialDocument = File.Exists(socialOutputPath) ? PublishListCsvDocument.Load(socialOutputPath) : null;
        var wordpressOutputPath = Path.Combine(csvDirectory, WordPressOutputFileName);
        var wordpressDocument = File.Exists(wordpressOutputPath) ? PublishListCsvDocument.Load(wordpressOutputPath) : null;
        EnsureSocialColumns(socialDocument);

        var socialRows = socialDocument?.Rows.ToList() ?? new List<PublishListCsvRow>();
        var socialIndex = BuildSocialIndex(socialDocument, csvDirectory);
        var wordpressIndex = BuildWordPressIndex(wordpressDocument, csvDirectory);
        var rows = ReadRows(document)
            .OrderBy(x => x.PublishDate)
            .ThenBy(x => x.Row.RowIndex)
            .ToList();

        var normalizedDateFilter = NormalizeDateFilter(options.PublishDateFilter);
        if (!string.IsNullOrWhiteSpace(normalizedDateFilter))
        {
            rows = rows
                .Where(x => string.Equals(x.PublishDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), normalizedDateFilter, StringComparison.Ordinal))
                .ToList();
            Console.WriteLine($"Date filter: {normalizedDateFilter}");
        }

        if (options.MaxCount.HasValue)
        {
            rows = rows.Take(options.MaxCount.Value).ToList();
        }

        ValidateDailyBatch(rows, wordpressDocument, wordpressIndex, csvDirectory, articlesDirectory, options);

        using var httpClient = options.DryRun ? null : CreateHttpClient(options);
        var processedCount = 0;
        var dateCounters = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in rows)
        {
            var articlePath = ResolveArticlePath(item, csvDirectory, articlesDirectory, dateCounters);
            var imagePath = ResolveImagePath(item, csvDirectory, articlePath);

            if (!MatchesArticleFilter(options.ArticleFileFilter, articlePath, csvDirectory))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(articlePath) || !File.Exists(articlePath))
            {
                Console.WriteLine($"Skipped: article file was not found | {item.Topic}");
                continue;
            }

            if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
            {
                Console.WriteLine($"Skipped: image file was not found | {item.Topic}");
                continue;
            }

            HydrateWordPressPublication(item, articlePath, wordpressDocument, wordpressIndex);
            if (string.IsNullOrWhiteSpace(item.WpPostId) || string.IsNullOrWhiteSpace(item.WpPostUrl))
            {
                Console.WriteLine($"Skipped: WordPress post was not published yet | {item.Topic}");
                continue;
            }

            var socialKey = BuildSocialKey(item.PublishDate, articlePath, item.Topic);
            socialIndex.TryGetValue(socialKey, out var existingSocialRow);
            if (!options.Republish && existingSocialRow != null)
            {
                var existingPinId = existingSocialRow.GetValue(socialDocument!, "Pinterest_Pin_Id", "PinterestPinId");
                if (!string.IsNullOrWhiteSpace(existingPinId))
                {
                    Console.WriteLine($"Skipped: already published in {SocialOutputFileName} | {item.Topic}");
                    continue;
                }
            }

            var articleContent = await File.ReadAllTextAsync(articlePath, Encoding.UTF8).ConfigureAwait(false);
            var article = ArticleDocumentParser.Parse(articleContent);
            var metadata = ResolvePinMetadata(item, article);
            if (!metadata.IsValid)
            {
                Console.WriteLine($"Skipped: Pinterest metadata is incomplete | {item.Topic}");
                continue;
            }

            var boardId = ResolveBoardId(item, options);
            if (string.IsNullOrWhiteSpace(boardId))
            {
                Console.WriteLine($"Skipped: board id is missing | {item.Topic}");
                continue;
            }

            var sectionId = ResolveBoardSectionId(item, options);
            var link = ResolvePinLink(item, article, options);
            var relativeArticlePath = ToRelativePath(csvDirectory, articlePath);
            var relativeImagePath = ToRelativePath(csvDirectory, imagePath);

            if (options.DryRun)
            {
                Console.WriteLine($"Dry-run: {item.Topic} | {item.PublishDate} | board={boardId}");
                processedCount++;
                continue;
            }

            socialDocument ??= CreateSocialOutputDocument(socialOutputPath, document);
            EnsureSocialColumns(socialDocument);

            var targetRow = existingSocialRow ?? new PublishListCsvRow(socialRows.Count, new List<string>());
            if (existingSocialRow == null)
            {
                socialRows.Add(targetRow);
                socialIndex[socialKey] = targetRow;
            }

            CopySourceValues(item.Row, targetRow, document, socialDocument);
            targetRow.SetValue(socialDocument, "Article_File", relativeArticlePath);
            targetRow.SetValue(socialDocument, "Image_File", relativeImagePath);
            targetRow.SetValue(socialDocument, "Pin_Title", metadata.Title);
            targetRow.SetValue(socialDocument, "Pin_Description", metadata.Description);
            targetRow.SetValue(socialDocument, "Alt_Text", metadata.AltText);
            targetRow.SetValue(socialDocument, "Hashtags", metadata.Hashtags);
            targetRow.SetValue(socialDocument, "Pinterest_Board_Id", boardId);
            targetRow.SetValue(socialDocument, "Pinterest_Board_Section_Id", sectionId);
            targetRow.SetValue(socialDocument, "Social_Link", link);
            targetRow.SetValue(socialDocument, "Slug", item.Slug);

            try
            {
                var createdPin = await CreatePinAsync(httpClient!, options, boardId, sectionId, metadata, link, imagePath).ConfigureAwait(false);
                targetRow.SetValue(socialDocument, "Pinterest_Pin_Id", createdPin.Id);
                targetRow.SetValue(socialDocument, "Pinterest_Pin_Url", createdPin.Url);
                targetRow.SetValue(socialDocument, "Publish_Result", $"OK pinterest {item.PublishDate}");

                Console.WriteLine($"Published: #{createdPin.Id} | {metadata.Title}");
                processedCount++;
            }
            catch (Exception ex)
            {
                targetRow.SetValue(socialDocument, "Publish_Result", ex.Message);
                Console.WriteLine($"Error: {item.Topic}");
                Console.WriteLine($" -> {ex.Message}");
            }
        }

        if (!options.DryRun && socialDocument != null)
        {
            socialDocument.SaveAs(socialOutputPath, socialRows);
        }

        return processedCount;
    }

    private static void EnsureSocialColumns(PublishListCsvDocument? document)
    {
        if (document == null)
        {
            return;
        }

        document.EnsureColumn("Article_File");
        document.EnsureColumn("Image_File");
        document.EnsureColumn("Pin_Title");
        document.EnsureColumn("Pin_Description");
        document.EnsureColumn("Alt_Text");
        document.EnsureColumn("Hashtags");
        document.EnsureColumn("Pinterest_Board_Id");
        document.EnsureColumn("Pinterest_Board_Section_Id");
        document.EnsureColumn("Pinterest_Pin_Id");
        document.EnsureColumn("Pinterest_Pin_Url");
        document.EnsureColumn("Social_Link");
        document.EnsureColumn("Publish_Result");
        document.EnsureColumn("Slug");
    }

    private static PublishListCsvDocument CreateSocialOutputDocument(string outputPath, PublishListCsvDocument sourceDocument)
    {
        File.WriteAllText(outputPath, string.Join(sourceDocument.Delimiter, sourceDocument.Headers) + Environment.NewLine, Encoding.UTF8);
        var document = PublishListCsvDocument.Load(outputPath);
        EnsureSocialColumns(document);
        return document;
    }

    private static HttpClient CreateHttpClient(PinterestPublishOptions options)
    {
        var client = new HttpClient
        {
            BaseAddress = new Uri("https://api.pinterest.com/v5/", UriKind.Absolute),
            Timeout = TimeSpan.FromMinutes(2)
        };

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.AccessToken);
        return client;
    }

    private static List<PinterestPublishItem> ReadRows(PublishListCsvDocument document)
    {
        var rows = new List<PinterestPublishItem>();
        foreach (var row in document.Rows)
        {
            var publishDateRaw = row.GetValue(document, "Yayin_Tarihi", "PublicationDate", "date", "publishdate");
            var topic = row.GetValue(document, "Konu_Basligi", "Topic", "Subject");
            var category = row.GetValue(document, "Kategori", "Category");
            if (!TryParsePublishDate(publishDateRaw, out var publishDate) || string.IsNullOrWhiteSpace(topic))
            {
                continue;
            }

            rows.Add(new PinterestPublishItem
            {
                Row = row,
                PublishDate = publishDate,
                PublishDateRaw = publishDateRaw,
                Topic = topic,
                Category = category,
                PromptFile = row.GetValue(document, "Prompt_File", "PromptFile"),
                ArticleFile = row.GetValue(document, "Article_File", "ArticleFile"),
                ImageFile = row.GetValue(document, "Image_File", "ImageFile"),
                Slug = row.GetValue(document, "Slug"),
                WpPostId = row.GetValue(document, "Wp_Post_Id", "WpPostId"),
                WpPostUrl = row.GetValue(document, "Wp_Post_Url", "WpPostUrl"),
                PinTitle = row.GetValue(document, "Pin_Title", "PinTitle"),
                PinDescription = row.GetValue(document, "Pin_Description", "PinDescription"),
                AltText = row.GetValue(document, "Alt_Text", "AltText"),
                Hashtags = row.GetValue(document, "Hashtags", "Pinterest_Hashtags", "PinterestHashtags")
            });
        }

        return rows;
    }

    private static bool TryParsePublishDate(string rawValue, out DateTime publishDate)
    {
        var formats = new[]
        {
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-dd HH:mm",
            "yyyy-MM-dd",
            "dd.MM.yyyy HH:mm:ss",
            "dd.MM.yyyy HH:mm",
            "dd.MM.yyyy",
            "dd/MM/yyyy HH:mm:ss",
            "dd/MM/yyyy HH:mm",
            "dd/MM/yyyy"
        };

        return DateTime.TryParseExact(rawValue, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out publishDate)
               || DateTime.TryParse(rawValue, CultureInfo.InvariantCulture, DateTimeStyles.None, out publishDate);
    }

    private static string NormalizeDateFilter(string? dateFilter)
    {
        if (string.IsNullOrWhiteSpace(dateFilter))
        {
            return string.Empty;
        }

        return TryParsePublishDate(dateFilter.Trim(), out var parsed)
            ? parsed.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : dateFilter.Trim();
    }

    private static string ResolveArticlePath(PinterestPublishItem item, string csvDirectory, string articlesDirectory, Dictionary<string, int> dateCounters)
    {
        if (!string.IsNullOrWhiteSpace(item.ArticleFile))
        {
            return ResolvePath(csvDirectory, item.ArticleFile);
        }

        var dateFolder = item.PublishDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (!dateCounters.TryGetValue(dateFolder, out var index))
        {
            index = 0;
        }

        index++;
        dateCounters[dateFolder] = index;
        var rootDirectory = OutputLayout.ResolveOutputDirectoryFromPublishList(Path.Combine(csvDirectory, "prompts_publish_list.csv"), articlesDirectory);
        return Path.Combine(rootDirectory, dateFolder, OutputLayout.BuildArticleFileName(index));
    }

    private static string ResolveImagePath(PinterestPublishItem item, string csvDirectory, string articlePath)
    {
        if (!string.IsNullOrWhiteSpace(item.ImageFile))
        {
            return ResolvePath(csvDirectory, item.ImageFile);
        }

        var articleDirectory = Path.GetDirectoryName(articlePath) ?? csvDirectory;
        var articleFileName = Path.GetFileNameWithoutExtension(articlePath);
        if (articleFileName.StartsWith("article-", StringComparison.OrdinalIgnoreCase))
        {
            var imageFileBaseName = articleFileName.Replace("article-", "image-", StringComparison.OrdinalIgnoreCase);
            foreach (var extension in new[] { ".png", ".jpg", ".jpeg", ".webp" })
            {
                var candidatePath = Path.Combine(articleDirectory, imageFileBaseName + extension);
                if (File.Exists(candidatePath))
                {
                    return candidatePath;
                }
            }

            return Path.Combine(articleDirectory, imageFileBaseName + ".png");
        }

        return string.Empty;
    }

    private static string ResolvePath(string baseDirectory, string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        var candidates = new List<string>();
        if (Path.IsPathRooted(path))
        {
            candidates.Add(path);
            var remappedAbsolute = RemapLegacyFilesPath(path);
            if (!string.Equals(remappedAbsolute, path, StringComparison.OrdinalIgnoreCase))
            {
                candidates.Add(remappedAbsolute);
            }
        }
        else
        {
            candidates.Add(Path.GetFullPath(Path.Combine(baseDirectory, path)));
            var csvParentDirectory = Path.GetDirectoryName(baseDirectory) ?? baseDirectory;
            candidates.Add(Path.GetFullPath(Path.Combine(csvParentDirectory, path)));

            var trimmed = TrimProjectFolderPrefix(path);
            if (!string.Equals(trimmed, path, StringComparison.OrdinalIgnoreCase))
            {
                candidates.Add(Path.GetFullPath(Path.Combine(baseDirectory, trimmed)));
                candidates.Add(Path.GetFullPath(Path.Combine(csvParentDirectory, trimmed)));
            }
        }

        foreach (var candidate in candidates.Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (File.Exists(candidate) || Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        return Path.GetFullPath(candidates.First());
    }

    private static string RemapLegacyFilesPath(string path)
    {
        var normalized = path.Replace('\\', '/');
        var remapped = normalized
            .Replace("/iprompt-backend/src/files/", "/files/", StringComparison.OrdinalIgnoreCase)
            .Replace("/src/files/", "/files/", StringComparison.OrdinalIgnoreCase);

        return remapped.Replace('/', Path.DirectorySeparatorChar);
    }

    private static string TrimProjectFolderPrefix(string path)
    {
        var normalized = path.Replace('\\', '/');
        if (normalized.StartsWith("src/", StringComparison.OrdinalIgnoreCase))
        {
            return normalized["src/".Length..].Replace('/', Path.DirectorySeparatorChar);
        }

        return path;
    }

    private static bool MatchesArticleFilter(string? articleFileFilter, string articlePath, string csvDirectory)
    {
        if (string.IsNullOrWhiteSpace(articleFileFilter))
        {
            return true;
        }

        var articleFullPath = Path.GetFullPath(articlePath);
        var candidates = BuildFilterCandidates(articleFileFilter, csvDirectory);
        return candidates.Any(candidate => string.Equals(articleFullPath, candidate, StringComparison.OrdinalIgnoreCase));
    }

    private static IReadOnlyCollection<string> BuildFilterCandidates(string articleFileFilter, string csvDirectory)
    {
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (Path.IsPathRooted(articleFileFilter))
        {
            candidates.Add(Path.GetFullPath(articleFileFilter));
            return candidates;
        }

        var csvParentDirectory = Path.GetDirectoryName(csvDirectory) ?? csvDirectory;
        candidates.Add(Path.GetFullPath(Path.Combine(csvDirectory, articleFileFilter)));
        candidates.Add(Path.GetFullPath(Path.Combine(csvParentDirectory, articleFileFilter)));
        candidates.Add(Path.GetFullPath(articleFileFilter));
        return candidates;
    }

    private static Dictionary<string, PublishListCsvRow> BuildSocialIndex(PublishListCsvDocument? socialDocument, string csvDirectory)
    {
        var index = new Dictionary<string, PublishListCsvRow>(StringComparer.OrdinalIgnoreCase);
        if (socialDocument == null)
        {
            return index;
        }

        foreach (var row in socialDocument.Rows)
        {
            var publishDateRaw = row.GetValue(socialDocument, "Yayin_Tarihi", "PublicationDate", "date", "publishdate");
            var articleFile = row.GetValue(socialDocument, "Article_File", "ArticleFile");
            var topic = row.GetValue(socialDocument, "Konu_Basligi", "Topic", "Subject");
            if (!TryParsePublishDate(publishDateRaw, out var publishDate))
            {
                continue;
            }

            var articlePath = string.IsNullOrWhiteSpace(articleFile)
                ? string.Empty
                : Path.IsPathRooted(articleFile)
                    ? articleFile
                    : Path.GetFullPath(Path.Combine(csvDirectory, articleFile));

            var key = BuildSocialKey(publishDate, articlePath, topic);
            if (!index.ContainsKey(key))
            {
                index[key] = row;
            }
        }

        return index;
    }

    private static Dictionary<string, PublishListCsvRow> BuildWordPressIndex(PublishListCsvDocument? wordpressDocument, string csvDirectory)
    {
        var index = new Dictionary<string, PublishListCsvRow>(StringComparer.OrdinalIgnoreCase);
        if (wordpressDocument == null)
        {
            return index;
        }

        foreach (var row in wordpressDocument.Rows)
        {
            var publishDateRaw = row.GetValue(wordpressDocument, "Yayin_Tarihi", "PublicationDate", "date", "publishdate");
            var articleFile = row.GetValue(wordpressDocument, "Article_File", "ArticleFile");
            var topic = row.GetValue(wordpressDocument, "Konu_Basligi", "Topic", "Subject");
            if (!TryParsePublishDate(publishDateRaw, out var publishDate))
            {
                continue;
            }

            var articlePath = string.IsNullOrWhiteSpace(articleFile)
                ? string.Empty
                : Path.IsPathRooted(articleFile)
                    ? articleFile
                    : Path.GetFullPath(Path.Combine(csvDirectory, articleFile));

            var key = BuildSocialKey(publishDate, articlePath, topic);
            if (!index.ContainsKey(key))
            {
                index[key] = row;
            }
        }

        return index;
    }

    private static string BuildSocialKey(DateTime publishDate, string articlePath, string topic)
    {
        var datePart = publishDate.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        var articlePart = string.IsNullOrWhiteSpace(articlePath) ? topic.Trim() : Path.GetFullPath(articlePath);
        return $"{datePart}|{articlePart}".ToLowerInvariant();
    }

    private static void CopySourceValues(PublishListCsvRow sourceRow, PublishListCsvRow targetRow, PublishListCsvDocument sourceDocument, PublishListCsvDocument targetDocument)
    {
        foreach (var header in sourceDocument.Headers)
        {
            var value = sourceRow.GetValue(sourceDocument, header);
            targetRow.SetValue(targetDocument, header, value);
        }
    }

    private static string ToRelativePath(string rootDirectory, string path)
    {
        return string.IsNullOrWhiteSpace(path) ? string.Empty : Path.GetRelativePath(rootDirectory, path);
    }

    private static PinMetadata ResolvePinMetadata(PinterestPublishItem item, ParsedArticleDocument article)
    {
        var title = FirstNonEmpty(item.PinTitle, article.Pinterest.Title, article.Title, item.Topic);
        var description = FirstNonEmpty(item.PinDescription, article.Pinterest.Description);
        var altText = FirstNonEmpty(item.AltText, article.Pinterest.AltText, item.Topic);
        var hashtags = FirstNonEmpty(item.Hashtags, article.Pinterest.Hashtags);

        return new PinMetadata
        {
            Title = title,
            Description = description,
            AltText = altText,
            Hashtags = hashtags
        };
    }

    private static string FirstNonEmpty(params string[] values)
    {
        return values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim() ?? string.Empty;
    }

    private static string ResolveBoardId(PinterestPublishItem item, PinterestPublishOptions options)
    {
        if (!string.IsNullOrWhiteSpace(item.Category))
        {
            return options.BoardMap.TryGetValue(item.Category, out var mappedBoardId) && !string.IsNullOrWhiteSpace(mappedBoardId)
                ? mappedBoardId
                : string.Empty;
        }

        if (options.BoardMap.TryGetValue(item.Category, out var fallbackMappedBoardId) && !string.IsNullOrWhiteSpace(fallbackMappedBoardId))
        {
            return fallbackMappedBoardId;
        }

        return options.DefaultBoardId;
    }

    private static string ResolveBoardSectionId(PinterestPublishItem item, PinterestPublishOptions options)
    {
        if (string.IsNullOrWhiteSpace(item.Category))
        {
            return string.Empty;
        }

        if (options.BoardSectionMap.TryGetValue(item.Category, out var mappedSectionId))
        {
            return mappedSectionId;
        }

        return string.Empty;
    }

    private static string ResolvePinLink(PinterestPublishItem item, ParsedArticleDocument article, PinterestPublishOptions options)
    {
        if (!string.IsNullOrWhiteSpace(item.WpPostUrl))
        {
            return item.WpPostUrl;
        }

        var slug = FirstNonEmpty(item.Slug, article.Slug);
        if (string.IsNullOrWhiteSpace(slug) || string.IsNullOrWhiteSpace(options.LinkBaseUrl))
        {
            return string.Empty;
        }

        return options.LinkBaseUrl.TrimEnd('/') + "/" + slug.TrimStart('/');
    }

    private static void ValidateDailyBatch(
        IReadOnlyList<PinterestPublishItem> rows,
        PublishListCsvDocument? wordpressDocument,
        IReadOnlyDictionary<string, PublishListCsvRow> wordpressIndex,
        string csvDirectory,
        string articlesDirectory,
        PinterestPublishOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.PublishDateFilter) || !options.RequireDailyBatchValidation)
        {
            return;
        }

        var requiredCount = options.RequiredDailyCount ?? options.MaxCount ?? 5;
        if (requiredCount <= 0)
        {
            return;
        }

        if (rows.Count < requiredCount)
        {
            throw new InvalidOperationException(
                $"Pinterest publish aborted: {options.PublishDateFilter} icin en az {requiredCount} kayit bekleniyordu, ancak {rows.Count} bulundu.");
        }

        var missingImages = new List<string>();
        var unpublishedPosts = new List<string>();
        var dateCounters = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in rows.Take(requiredCount))
        {
            var articlePath = ResolveArticlePath(item, csvDirectory, articlesDirectory, dateCounters);
            var imagePath = ResolveImagePath(item, csvDirectory, articlePath);

            if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
            {
                missingImages.Add(item.Topic);
            }

            var publication = ResolveWordPressPublication(item, articlePath, wordpressDocument, wordpressIndex);
            if (string.IsNullOrWhiteSpace(publication.PostId) || string.IsNullOrWhiteSpace(publication.PostUrl))
            {
                unpublishedPosts.Add(item.Topic);
            }
        }

        if (missingImages.Count > 0 || unpublishedPosts.Count > 0)
        {
            var errors = new List<string>();
            if (unpublishedPosts.Count > 0)
            {
                errors.Add($"WordPress'te yayinlanmamis kayitlar: {string.Join(", ", unpublishedPosts)}");
            }

            if (missingImages.Count > 0)
            {
                errors.Add($"gorseli eksik kayitlar: {string.Join(", ", missingImages)}");
            }

            throw new InvalidOperationException($"Pinterest publish aborted: {string.Join(" | ", errors)}");
        }
    }

    private static void HydrateWordPressPublication(
        PinterestPublishItem item,
        string articlePath,
        PublishListCsvDocument? wordpressDocument,
        IReadOnlyDictionary<string, PublishListCsvRow> wordpressIndex)
    {
        var publication = ResolveWordPressPublication(item, articlePath, wordpressDocument, wordpressIndex);
        if (string.IsNullOrWhiteSpace(item.WpPostId))
        {
            item.WpPostId = publication.PostId;
        }

        if (string.IsNullOrWhiteSpace(item.WpPostUrl))
        {
            item.WpPostUrl = publication.PostUrl;
        }
    }

    private static WordPressPublication ResolveWordPressPublication(
        PinterestPublishItem item,
        string articlePath,
        PublishListCsvDocument? wordpressDocument,
        IReadOnlyDictionary<string, PublishListCsvRow> wordpressIndex)
    {
        if (!string.IsNullOrWhiteSpace(item.WpPostId) && !string.IsNullOrWhiteSpace(item.WpPostUrl))
        {
            return new WordPressPublication
            {
                PostId = item.WpPostId,
                PostUrl = item.WpPostUrl
            };
        }

        var publishedKey = BuildSocialKey(item.PublishDate, articlePath, item.Topic);
        if (wordpressDocument != null && wordpressIndex.TryGetValue(publishedKey, out var publishedRow))
        {
            return new WordPressPublication
            {
                PostId = publishedRow.GetValue(wordpressDocument, "Wp_Post_Id", "WpPostId"),
                PostUrl = publishedRow.GetValue(wordpressDocument, "Wp_Post_Url", "WpPostUrl")
            };
        }

        return WordPressPublication.Empty;
    }

    private static async Task<CreatedPinterestPin> CreatePinAsync(HttpClient httpClient, PinterestPublishOptions options, string boardId, string sectionId, PinMetadata metadata, string link, string imagePath)
    {
        var imageBytes = await File.ReadAllBytesAsync(imagePath).ConfigureAwait(false);
        var requestPayload = new Dictionary<string, object?>
        {
            ["board_id"] = boardId,
            ["title"] = metadata.Title,
            ["description"] = BuildDescription(metadata),
            ["alt_text"] = metadata.AltText,
            ["link"] = string.IsNullOrWhiteSpace(link) ? null : link,
            ["board_section_id"] = string.IsNullOrWhiteSpace(sectionId) ? null : sectionId,
            ["media_source"] = new Dictionary<string, object?>
            {
                ["source_type"] = "image_base64",
                ["content_type"] = DetermineContentType(imagePath),
                ["data"] = Convert.ToBase64String(imageBytes)
            }
        };

        var payloadJson = JsonSerializer.Serialize(requestPayload);
        using var request = new HttpRequestMessage(HttpMethod.Post, "pins")
        {
            Content = new StringContent(payloadJson, Encoding.UTF8, "application/json")
        };

        using var response = await httpClient.SendAsync(request).ConfigureAwait(false);
        var responseBody = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Pinterest API error: {(int)response.StatusCode} - {responseBody}");
        }

        using var document = JsonDocument.Parse(responseBody);
        var root = document.RootElement;
        var pinId = root.TryGetProperty("id", out var idElement) ? idElement.GetString() ?? string.Empty : string.Empty;
        if (string.IsNullOrWhiteSpace(pinId))
        {
            throw new InvalidOperationException("Pinterest API returned success but did not include a pin id.");
        }

        return new CreatedPinterestPin
        {
            Id = pinId,
            Url = BuildPinterestPinUrl(options.Username, pinId)
        };
    }

    private static string BuildDescription(PinMetadata metadata)
    {
        if (string.IsNullOrWhiteSpace(metadata.Hashtags))
        {
            return metadata.Description;
        }

        if (string.IsNullOrWhiteSpace(metadata.Description))
        {
            return metadata.Hashtags;
        }

        return $"{metadata.Description}{Environment.NewLine}{Environment.NewLine}{metadata.Hashtags}";
    }

    private static string DetermineContentType(string imagePath)
    {
        var extension = Path.GetExtension(imagePath).ToLowerInvariant();
        return extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            _ => "image/png"
        };
    }

    private static string BuildPinterestPinUrl(string? username, string pinId)
    {
        if (string.IsNullOrWhiteSpace(pinId))
        {
            return string.Empty;
        }

        return !string.IsNullOrWhiteSpace(username)
            ? $"https://www.pinterest.com/{username.Trim().Trim('/')}/pin/{pinId}/"
            : $"https://www.pinterest.com/pin/{pinId}/";
    }

    private sealed class PinterestPublishItem
    {
        public PublishListCsvRow Row { get; set; } = null!;
        public DateTime PublishDate { get; set; }
        public string PublishDateRaw { get; set; } = string.Empty;
        public string Topic { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string PromptFile { get; set; } = string.Empty;
        public string ArticleFile { get; set; } = string.Empty;
        public string ImageFile { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string WpPostId { get; set; } = string.Empty;
        public string WpPostUrl { get; set; } = string.Empty;
        public string PinTitle { get; set; } = string.Empty;
        public string PinDescription { get; set; } = string.Empty;
        public string AltText { get; set; } = string.Empty;
        public string Hashtags { get; set; } = string.Empty;
    }

    private sealed class PinMetadata
    {
        public string Title { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public string AltText { get; init; } = string.Empty;
        public string Hashtags { get; init; } = string.Empty;
        public bool IsValid =>
            !string.IsNullOrWhiteSpace(Title) &&
            !string.IsNullOrWhiteSpace(Description) &&
            !string.IsNullOrWhiteSpace(AltText);
    }

    private sealed class CreatedPinterestPin
    {
        public string Id { get; init; } = string.Empty;
        public string Url { get; init; } = string.Empty;
    }

    private sealed class WordPressPublication
    {
        public static WordPressPublication Empty { get; } = new();
        public string PostId { get; init; } = string.Empty;
        public string PostUrl { get; init; } = string.Empty;
    }
}

public sealed class PinterestPublishOptions
{
    public string AccessToken { get; init; } = string.Empty;
    public string DefaultBoardId { get; init; } = string.Empty;
    public string Username { get; init; } = string.Empty;
    public string LinkBaseUrl { get; init; } = string.Empty;
    public int? MaxCount { get; init; }
    public bool DryRun { get; init; }
    public bool Republish { get; init; }
    public string? PublishDateFilter { get; init; }
    public string? ArticleFileFilter { get; init; }
    public bool RequireDailyBatchValidation { get; init; } = true;
    public int? RequiredDailyCount { get; init; }
    public IReadOnlyDictionary<string, string> BoardMap { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyDictionary<string, string> BoardSectionMap { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(AccessToken))
        {
            throw new ArgumentException("PINTEREST_ACCESS_TOKEN is not set.");
        }

        if (string.IsNullOrWhiteSpace(DefaultBoardId) && BoardMap.Count == 0)
        {
            throw new ArgumentException("PINTEREST_DEFAULT_BOARD_ID or PINTEREST_BOARD_MAP must be set.");
        }
    }
}
