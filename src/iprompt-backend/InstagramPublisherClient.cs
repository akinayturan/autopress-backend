using System.Globalization;
using System.Text;
using System.Text.Json;

namespace EskipanoPromptGenerator;

public sealed class InstagramPublisherClient
{
    private const string SocialOutputFileName = "prompts_publish_social.csv";

    public async Task<int> PublishAsync(string publishListCsvPath, string articlesDirectory, InstagramPublishOptions options)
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
        document.EnsureColumn("Wp_Image_Url");
        document.EnsureColumn("Wp_Post_Url");
        document.EnsureColumn("Slug");

        var csvDirectory = Path.GetDirectoryName(Path.GetFullPath(publishListCsvPath)) ?? Directory.GetCurrentDirectory();
        var socialOutputPath = Path.Combine(csvDirectory, SocialOutputFileName);
        var socialDocument = File.Exists(socialOutputPath) ? PublishListCsvDocument.Load(socialOutputPath) : null;
        EnsureSocialColumns(socialDocument);

        var socialRows = socialDocument?.Rows.ToList() ?? new List<PublishListCsvRow>();
        var socialIndex = BuildSocialIndex(socialDocument, csvDirectory);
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

            var socialKey = BuildSocialKey(item.PublishDate, articlePath, item.Topic);
            socialIndex.TryGetValue(socialKey, out var existingSocialRow);
            if (!options.Republish && existingSocialRow != null)
            {
                var existingMediaId = existingSocialRow.GetValue(socialDocument!, "Instagram_Media_Id", "InstagramMediaId");
                if (!string.IsNullOrWhiteSpace(existingMediaId))
                {
                    Console.WriteLine($"Skipped: already published in {SocialOutputFileName} | {item.Topic}");
                    continue;
                }
            }

            var articleContent = await File.ReadAllTextAsync(articlePath, Encoding.UTF8).ConfigureAwait(false);
            var article = ArticleDocumentParser.Parse(articleContent);
            var caption = BuildCaption(item, article, options);
            if (string.IsNullOrWhiteSpace(caption))
            {
                Console.WriteLine($"Skipped: Instagram caption is empty | {item.Topic}");
                continue;
            }

            var imageUrl = ResolveImageUrl(item, options, csvDirectory, imagePath);
            if (string.IsNullOrWhiteSpace(imageUrl))
            {
                Console.WriteLine($"Skipped: public image URL is missing | {item.Topic}");
                continue;
            }

            var relativeArticlePath = ToRelativePath(csvDirectory, articlePath);
            var relativeImagePath = ToRelativePath(csvDirectory, imagePath);
            var socialLink = ResolveSocialLink(item, article, options);

            if (options.DryRun)
            {
                Console.WriteLine($"Dry-run: {item.Topic} | image={imageUrl}");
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
            targetRow.SetValue(socialDocument, "Instagram_Caption", caption);
            targetRow.SetValue(socialDocument, "Instagram_Image_Url", imageUrl);
            targetRow.SetValue(socialDocument, "Social_Link", socialLink);
            targetRow.SetValue(socialDocument, "Slug", item.Slug);

            try
            {
                var published = await PublishImagePostAsync(httpClient!, options, imageUrl, caption).ConfigureAwait(false);
                targetRow.SetValue(socialDocument, "Instagram_Creation_Id", published.CreationId);
                targetRow.SetValue(socialDocument, "Instagram_Media_Id", published.MediaId);
                targetRow.SetValue(socialDocument, "Instagram_Post_Url", BuildInstagramPostUrl(options.Username, published.MediaId));
                targetRow.SetValue(socialDocument, "Publish_Result", $"OK instagram {item.PublishDate}");

                Console.WriteLine($"Published: media={published.MediaId}");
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

    private static HttpClient CreateHttpClient(InstagramPublishOptions options)
    {
        return new HttpClient
        {
            BaseAddress = new Uri("https://graph.facebook.com/v22.0/", UriKind.Absolute),
            Timeout = TimeSpan.FromMinutes(2)
        };
    }

    private static void EnsureSocialColumns(PublishListCsvDocument? document)
    {
        if (document == null)
        {
            return;
        }

        document.EnsureColumn("Article_File");
        document.EnsureColumn("Image_File");
        document.EnsureColumn("Instagram_Caption");
        document.EnsureColumn("Instagram_Image_Url");
        document.EnsureColumn("Instagram_Creation_Id");
        document.EnsureColumn("Instagram_Media_Id");
        document.EnsureColumn("Instagram_Post_Url");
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

    private static List<InstagramPublishItem> ReadRows(PublishListCsvDocument document)
    {
        var rows = new List<InstagramPublishItem>();
        foreach (var row in document.Rows)
        {
            var publishDateRaw = row.GetValue(document, "Yayin_Tarihi", "PublicationDate", "date", "publishdate");
            var topic = row.GetValue(document, "Konu_Basligi", "Topic", "Subject");
            var category = row.GetValue(document, "Kategori", "Category");
            if (!TryParsePublishDate(publishDateRaw, out var publishDate) || string.IsNullOrWhiteSpace(topic))
            {
                continue;
            }

            rows.Add(new InstagramPublishItem
            {
                Row = row,
                PublishDate = publishDate,
                Topic = topic,
                Category = category,
                ArticleFile = row.GetValue(document, "Article_File", "ArticleFile"),
                ImageFile = row.GetValue(document, "Image_File", "ImageFile"),
                Slug = row.GetValue(document, "Slug"),
                WpPostUrl = row.GetValue(document, "Wp_Post_Url", "WpPostUrl"),
                WpImageUrl = row.GetValue(document, "Wp_Image_Url", "WpImageUrl"),
                InstagramCaption = row.GetValue(document, "Instagram_Caption", "InstagramCaption")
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

    private static string ResolveArticlePath(InstagramPublishItem item, string csvDirectory, string articlesDirectory, Dictionary<string, int> dateCounters)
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

    private static string ResolveImagePath(InstagramPublishItem item, string csvDirectory, string articlePath)
    {
        if (!string.IsNullOrWhiteSpace(item.ImageFile))
        {
            return ResolvePath(csvDirectory, item.ImageFile);
        }

        var articleDirectory = Path.GetDirectoryName(articlePath) ?? csvDirectory;
        var articleFileName = Path.GetFileNameWithoutExtension(articlePath);
        if (articleFileName.StartsWith("article-", StringComparison.OrdinalIgnoreCase))
        {
            var imageFileName = articleFileName.Replace("article-", "image-", StringComparison.OrdinalIgnoreCase) + ".png";
            return Path.Combine(articleDirectory, imageFileName);
        }

        return string.Empty;
    }

    private static string ResolvePath(string baseDirectory, string path)
    {
        if (Path.IsPathRooted(path))
        {
            return path;
        }

        return Path.GetFullPath(Path.Combine(baseDirectory, path));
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

    private static string BuildCaption(InstagramPublishItem item, ParsedArticleDocument article, InstagramPublishOptions options)
    {
        var baseCaption = FirstNonEmpty(item.InstagramCaption, article.Instagram.Caption, article.Pinterest.Description);
        var hashtags = FirstNonEmpty(article.Instagram.Hashtags, article.Pinterest.Hashtags);
        var link = ResolveSocialLink(item, article, options);

        var builder = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(baseCaption))
        {
            builder.Append(baseCaption.Trim());
        }

        if (!string.IsNullOrWhiteSpace(link))
        {
            if (builder.Length > 0)
            {
                builder.AppendLine().AppendLine();
            }

            builder.Append(link.Trim());
        }

        if (!string.IsNullOrWhiteSpace(hashtags))
        {
            if (builder.Length > 0)
            {
                builder.AppendLine().AppendLine();
            }

            builder.Append(hashtags.Trim());
        }

        return builder.ToString().Trim();
    }

    private static string ResolveImageUrl(InstagramPublishItem item, InstagramPublishOptions options, string csvDirectory, string imagePath)
    {
        if (!string.IsNullOrWhiteSpace(item.WpImageUrl))
        {
            return item.WpImageUrl.Trim();
        }

        if (string.IsNullOrWhiteSpace(options.ImageBaseUrl) || string.IsNullOrWhiteSpace(imagePath))
        {
            return string.Empty;
        }

        var relativePath = ToRelativePath(csvDirectory, imagePath).Replace('\\', '/');
        return options.ImageBaseUrl.TrimEnd('/') + "/" + relativePath.TrimStart('/');
    }

    private static string ResolveSocialLink(InstagramPublishItem item, ParsedArticleDocument article, InstagramPublishOptions options)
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

    private static string FirstNonEmpty(params string[] values)
    {
        return values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim() ?? string.Empty;
    }

    private static async Task<PublishedInstagramPost> PublishImagePostAsync(HttpClient httpClient, InstagramPublishOptions options, string imageUrl, string caption)
    {
        var creationId = await CreateMediaContainerAsync(httpClient, options, imageUrl, caption).ConfigureAwait(false);
        await WaitForContainerReadyAsync(httpClient, options, creationId).ConfigureAwait(false);
        var mediaId = await PublishContainerAsync(httpClient, options, creationId).ConfigureAwait(false);

        return new PublishedInstagramPost
        {
            CreationId = creationId,
            MediaId = mediaId
        };
    }

    private static async Task<string> CreateMediaContainerAsync(HttpClient httpClient, InstagramPublishOptions options, string imageUrl, string caption)
    {
        var form = new Dictionary<string, string>
        {
            ["image_url"] = imageUrl,
            ["caption"] = caption,
            ["access_token"] = options.AccessToken
        };

        using var response = await httpClient.PostAsync($"{options.InstagramUserId}/media", new FormUrlEncodedContent(form)).ConfigureAwait(false);
        var responseBody = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Instagram media creation error: {(int)response.StatusCode} - {responseBody}");
        }

        using var document = JsonDocument.Parse(responseBody);
        if (!document.RootElement.TryGetProperty("id", out var idElement))
        {
            throw new InvalidOperationException("Instagram media creation succeeded but no creation id was returned.");
        }

        return idElement.GetString() ?? string.Empty;
    }

    private static async Task WaitForContainerReadyAsync(HttpClient httpClient, InstagramPublishOptions options, string creationId)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            using var response = await httpClient.GetAsync($"{creationId}?fields=status_code,status&access_token={Uri.EscapeDataString(options.AccessToken)}").ConfigureAwait(false);
            var responseBody = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Instagram media status error: {(int)response.StatusCode} - {responseBody}");
            }

            using var document = JsonDocument.Parse(responseBody);
            var statusCode = document.RootElement.TryGetProperty("status_code", out var statusCodeElement)
                ? statusCodeElement.GetString() ?? string.Empty
                : string.Empty;

            if (string.Equals(statusCode, "FINISHED", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (string.Equals(statusCode, "ERROR", StringComparison.OrdinalIgnoreCase) || string.Equals(statusCode, "EXPIRED", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Instagram media container failed with status '{statusCode}'.");
            }

            await Task.Delay(TimeSpan.FromSeconds(3)).ConfigureAwait(false);
        }

        throw new InvalidOperationException("Instagram media container did not become ready in time.");
    }

    private static async Task<string> PublishContainerAsync(HttpClient httpClient, InstagramPublishOptions options, string creationId)
    {
        var form = new Dictionary<string, string>
        {
            ["creation_id"] = creationId,
            ["access_token"] = options.AccessToken
        };

        using var response = await httpClient.PostAsync($"{options.InstagramUserId}/media_publish", new FormUrlEncodedContent(form)).ConfigureAwait(false);
        var responseBody = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Instagram publish error: {(int)response.StatusCode} - {responseBody}");
        }

        using var document = JsonDocument.Parse(responseBody);
        if (!document.RootElement.TryGetProperty("id", out var idElement))
        {
            throw new InvalidOperationException("Instagram publish succeeded but no media id was returned.");
        }

        return idElement.GetString() ?? string.Empty;
    }

    private static string BuildInstagramPostUrl(string? username, string mediaId)
    {
        if (string.IsNullOrWhiteSpace(mediaId))
        {
            return string.Empty;
        }

        return !string.IsNullOrWhiteSpace(username)
            ? $"https://www.instagram.com/{username.Trim().Trim('/')}/"
            : string.Empty;
    }

    private sealed class InstagramPublishItem
    {
        public PublishListCsvRow Row { get; set; } = null!;
        public DateTime PublishDate { get; set; }
        public string Topic { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string ArticleFile { get; set; } = string.Empty;
        public string ImageFile { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string WpPostUrl { get; set; } = string.Empty;
        public string WpImageUrl { get; set; } = string.Empty;
        public string InstagramCaption { get; set; } = string.Empty;
    }

    private sealed class PublishedInstagramPost
    {
        public string CreationId { get; init; } = string.Empty;
        public string MediaId { get; init; } = string.Empty;
    }
}

public sealed class InstagramPublishOptions
{
    public string InstagramUserId { get; init; } = string.Empty;
    public string AccessToken { get; init; } = string.Empty;
    public string Username { get; init; } = string.Empty;
    public string LinkBaseUrl { get; init; } = string.Empty;
    public string ImageBaseUrl { get; init; } = string.Empty;
    public int? MaxCount { get; init; }
    public bool DryRun { get; init; }
    public bool Republish { get; init; }
    public string? PublishDateFilter { get; init; }
    public string? ArticleFileFilter { get; init; }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(InstagramUserId))
        {
            throw new ArgumentException("INSTAGRAM_USER_ID is not set.");
        }

        if (string.IsNullOrWhiteSpace(AccessToken))
        {
            throw new ArgumentException("INSTAGRAM_ACCESS_TOKEN is not set.");
        }
    }
}
