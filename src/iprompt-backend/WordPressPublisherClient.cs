using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace EskipanoPromptGenerator;

public sealed class WordPressPublisherClient
{
    private static readonly CultureInfo WordPressTitleCulture = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly HashSet<string> LowercaseTitleWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "an", "and", "as", "at", "but", "by", "for", "from", "if", "in", "into", "nor", "of", "on", "or", "per", "the", "to", "via", "with",
        "da", "de", "del", "des", "di", "do", "dos", "du", "el", "en", "la", "las", "le", "lo", "los", "o", "y",
        "ama", "bir", "bu", "da", "de", "gibi", "için", "ile", "ki", "mi", "mu", "mü", "ne", "ve", "veya", "ya"
    };

    public async Task<int> PublishAsync(string publishListCsvPath, string articlesDirectory, WordPressPublishOptions options)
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
        document.EnsureColumn("Wp_Image_Url");
        document.EnsureColumn("Publish_Result");
        document.EnsureColumn("Slug");

        var csvDirectory = Path.GetDirectoryName(System.IO.Path.GetFullPath(publishListCsvPath)) ?? Directory.GetCurrentDirectory();
        var publishOutputPath = System.IO.Path.Combine(csvDirectory, "prompts_publish_wp.csv");
        var publishedDocument = File.Exists(publishOutputPath) ? PublishListCsvDocument.Load(publishOutputPath) : null;
        publishedDocument?.EnsureColumn("Article_File");
        publishedDocument?.EnsureColumn("Wp_Post_Id");
        var publishedIndex = BuildPublishedIndex(publishedDocument, csvDirectory);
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

        using var httpClient = CreateHttpClient(options);
        var categoryCache = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var tagCache = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var processedCount = 0;
        var publishedRows = publishedDocument?.Rows.ToList() ?? new List<PublishListCsvRow>();
        var dateCounters = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var matchedFilter = false;

        foreach (var item in rows)
        {
            var row = item.Row;
            var articlePath = ResolveArticlePath(item, csvDirectory, articlesDirectory, dateCounters);
            var imagePath = ResolveImagePath(item, csvDirectory, articlePath);

            if (!MatchesArticleFilter(options.ArticleFileFilter, articlePath, csvDirectory))
            {
                continue;
            }

            matchedFilter = true;

            var publishedKey = BuildPublishedKey(item.PublishDate, articlePath, item.Topic);
            publishedIndex.TryGetValue(publishedKey, out var existingPublishedRow);
            if (!options.Republish && existingPublishedRow != null)
            {
                var existingPostId = existingPublishedRow.GetValue(publishedDocument!, "Wp_Post_Id", "WpPostId");
                if (!string.IsNullOrWhiteSpace(existingPostId))
                {
                    Console.WriteLine($"Skipped: already published in prompts_publish_wp.csv | {item.Topic}");
                    continue;
                }
            }

            if (!string.IsNullOrWhiteSpace(item.WpPostId) && !options.Republish)
            {
                Console.WriteLine($"Skipped: existing Wp_Post_Id found | {item.Topic}");
                continue;
            }

            if (string.IsNullOrWhiteSpace(articlePath) || !File.Exists(articlePath))
            {
                row.SetValue(document, "Publish_Result", $"Article file was not found: {articlePath}");
                Console.WriteLine($"Error: article file was not found | {item.Topic}");
                continue;
            }

            row.SetValue(document, "Article_File", ToRelativePath(csvDirectory, articlePath));
            if (!string.IsNullOrWhiteSpace(imagePath))
            {
                row.SetValue(document, "Image_File", ToRelativePath(csvDirectory, imagePath));
            }

            if (options.DryRun)
            {
                row.SetValue(document, "Publish_Result", $"DRY-RUN {options.Status} {item.PublishDate}");
                Console.WriteLine($"Dry-run: {item.Topic} | {item.PublishDate} | {articlePath}");
                processedCount++;
                continue;
            }

            try
            {
                var content = await File.ReadAllTextAsync(articlePath, Encoding.UTF8).ConfigureAwait(false);
                var article = ArticleDocumentParser.Parse(content);
                var categoryId = await ResolveCategoryIdAsync(httpClient, options, item.Category, categoryCache).ConfigureAwait(false);
                var tagIds = await ResolveTagIdsAsync(httpClient, article.Tags, tagCache).ConfigureAwait(false);
                var resolvedSlug = !string.IsNullOrWhiteSpace(article.Slug) ? article.Slug : item.Slug;
                var media = await UploadImageIfPresentAsync(httpClient, imagePath, resolvedSlug).ConfigureAwait(false);
                var post = await UpsertPostAsync(httpClient, options, item, article, categoryId, tagIds, media?.Id).ConfigureAwait(false);

                row.SetValue(document, "Slug", resolvedSlug);
                row.SetValue(document, "Wp_Post_Id", post.Id.ToString(CultureInfo.InvariantCulture));
                row.SetValue(document, "Wp_Post_Url", post.Url);
                row.SetValue(document, "Wp_Image_Url", media?.Url ?? string.Empty);
                row.SetValue(document, "Publish_Result", $"OK {options.Status} {item.PublishDate}");

                if (existingPublishedRow != null)
                {
                    CopyRowValues(row, existingPublishedRow, document, publishedDocument!);
                }
                else
                {
                    publishedDocument ??= CreatePublishOutputDocument(publishOutputPath, document);
                    publishedDocument.EnsureColumn("Article_File");
                    publishedDocument.EnsureColumn("Image_File");
                    publishedDocument.EnsureColumn("Wp_Post_Id");
                    publishedDocument.EnsureColumn("Wp_Post_Url");
                    publishedDocument.EnsureColumn("Wp_Image_Url");
                    publishedDocument.EnsureColumn("Publish_Result");
                    publishedDocument.EnsureColumn("Slug");

                    var newPublishedRow = new PublishListCsvRow(publishedRows.Count, row.Values.ToList());
                    newPublishedRow.EnsureColumnCount(publishedDocument.Headers.Count);
                    CopyRowValues(row, newPublishedRow, document, publishedDocument);
                    publishedRows.Add(newPublishedRow);
                    publishedIndex[publishedKey] = newPublishedRow;
                }

                Console.WriteLine(media != null
                    ? $"Published: #{post.Id} | {article.Title} | Featured image uploaded"
                    : $"Published: #{post.Id} | {article.Title} | No featured image uploaded");
                processedCount++;
            }
            catch (Exception ex)
            {
                row.SetValue(document, "Publish_Result", ex.Message);
                Console.WriteLine($"Error: {item.Topic}");
                Console.WriteLine($" -> {ex.Message}");
            }
        }

        if (!string.IsNullOrWhiteSpace(options.ArticleFileFilter) && !matchedFilter)
        {
            throw new FileNotFoundException($"No publish-list row matched article file '{options.ArticleFileFilter}'.");
        }

        (publishedDocument ?? CreatePublishOutputDocument(publishOutputPath, document)).SaveAs(publishOutputPath, publishedRows);

        return processedCount;
    }

    private static PublishListCsvDocument CreatePublishOutputDocument(string publishOutputPath, PublishListCsvDocument sourceDocument)
    {
        File.WriteAllText(publishOutputPath, string.Join(sourceDocument.Delimiter, sourceDocument.Headers) + Environment.NewLine, Encoding.UTF8);
        return PublishListCsvDocument.Load(publishOutputPath);
    }

    private static Dictionary<string, PublishListCsvRow> BuildPublishedIndex(PublishListCsvDocument? publishedDocument, string csvDirectory)
    {
        var index = new Dictionary<string, PublishListCsvRow>(StringComparer.OrdinalIgnoreCase);
        if (publishedDocument == null)
        {
            return index;
        }

        foreach (var row in publishedDocument.Rows)
        {
            var publishDateRaw = row.GetValue(publishedDocument, "Yayin_Tarihi", "PublicationDate", "date", "publishdate");
            var articleFile = row.GetValue(publishedDocument, "Article_File", "ArticleFile");
            var topic = row.GetValue(publishedDocument, "Konu_Basligi", "Topic", "Subject");
            if (!TryParsePublishDate(publishDateRaw, out var publishDate))
            {
                continue;
            }

            var articlePath = string.IsNullOrWhiteSpace(articleFile)
                ? string.Empty
                : Path.IsPathRooted(articleFile)
                    ? articleFile
                    : Path.GetFullPath(Path.Combine(csvDirectory, articleFile));

            var key = BuildPublishedKey(publishDate, articlePath, topic);
            if (!index.ContainsKey(key))
            {
                index[key] = row;
            }
        }

        return index;
    }

    private static string BuildPublishedKey(DateTime publishDate, string articlePath, string topic)
    {
        var datePart = publishDate.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        var articlePart = string.IsNullOrWhiteSpace(articlePath) ? topic.Trim() : Path.GetFullPath(articlePath);
        return $"{datePart}|{articlePart}".ToLowerInvariant();
    }

    private static void CopyRowValues(PublishListCsvRow sourceRow, PublishListCsvRow targetRow, PublishListCsvDocument sourceDocument, PublishListCsvDocument targetDocument)
    {
        foreach (var header in sourceDocument.Headers)
        {
            var value = sourceRow.GetValue(sourceDocument, header);
            targetRow.SetValue(targetDocument, header, value);
        }
    }

    private static HttpClient CreateHttpClient(WordPressPublishOptions options)
    {
        var client = new HttpClient
        {
            BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/", UriKind.Absolute),
            Timeout = TimeSpan.FromMinutes(2)
        };

        var token = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{options.Username}:{options.ApplicationPassword}"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", token);
        return client;
    }

    private static List<WordPressPublishItem> ReadRows(PublishListCsvDocument document)
    {
        var rows = new List<WordPressPublishItem>();
        foreach (var row in document.Rows)
        {
            var publishDateRaw = row.GetValue(document, "Yayin_Tarihi", "PublicationDate", "date", "publishdate");
            var topic = row.GetValue(document, "Konu_Basligi", "Topic", "Subject");
            var category = row.GetValue(document, "Kategori", "Category");
            var articleFile = row.GetValue(document, "Article_File", "ArticleFile");
            var imageFile = row.GetValue(document, "Image_File", "ImageFile");
            var slug = row.GetValue(document, "Slug");
            var wpPostId = row.GetValue(document, "Wp_Post_Id", "WpPostId");

            if (!TryParsePublishDate(publishDateRaw, out var publishDate) || string.IsNullOrWhiteSpace(topic))
            {
                continue;
            }

            rows.Add(new WordPressPublishItem
            {
                Row = row,
                PublishDate = publishDate,
                PublishDateRaw = publishDateRaw,
                Topic = topic,
                Category = category,
                ArticleFile = articleFile,
                ImageFile = imageFile,
                Slug = slug,
                WpPostId = wpPostId
            });
        }

        return rows;
    }

    private static string ResolveArticlePath(WordPressPublishItem item, string csvDirectory, string articlesDirectory, Dictionary<string, int> dateCounters)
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

        dateCounters[dateFolder] = index + 1;
        var articlesRoot = OutputLayout.ResolveOutputDirectoryFromPublishList(System.IO.Path.Combine(csvDirectory, "prompts_publish_list.csv"), articlesDirectory);
        return System.IO.Path.Combine(articlesRoot, dateFolder, OutputLayout.BuildArticleFileName(index + 1));
    }

    private static string ResolveImagePath(WordPressPublishItem item, string csvDirectory, string resolvedArticlePath)
    {
        if (!string.IsNullOrWhiteSpace(item.ImageFile))
        {
            return ResolvePath(csvDirectory, item.ImageFile);
        }

        if (string.IsNullOrWhiteSpace(resolvedArticlePath))
        {
            return string.Empty;
        }

        var dateFolder = System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(resolvedArticlePath) ?? string.Empty);
        var articleName = System.IO.Path.GetFileNameWithoutExtension(resolvedArticlePath);
        var suffix = articleName.StartsWith("article-", StringComparison.OrdinalIgnoreCase)
            ? articleName["article-".Length..]
            : "1";

        var imageDirectory = System.IO.Path.GetDirectoryName(resolvedArticlePath) ?? csvDirectory;
        var imageBaseName = $"image-{suffix}";
        var preferredExtensions = new[] { ".png", ".jpg", ".jpeg" };

        foreach (var extension in preferredExtensions)
        {
            var candidate = System.IO.Path.Combine(imageDirectory, $"{imageBaseName}{extension}");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return System.IO.Path.Combine(imageDirectory, $"{imageBaseName}.png");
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

    private static async Task<int?> ResolveCategoryIdAsync(HttpClient client, WordPressPublishOptions options, string categoryName, Dictionary<string, int> categoryCache)
    {
        if (string.IsNullOrWhiteSpace(categoryName))
        {
            return null;
        }

        if (categoryCache.TryGetValue(categoryName, out var cachedId))
        {
            return cachedId;
        }

        var mappedSlug = ResolveMappedCategorySlug(options.CategoryMap, categoryName);
        var searchUrl = !string.IsNullOrWhiteSpace(mappedSlug)
            ? $"wp-json/wp/v2/categories?slug={Uri.EscapeDataString(mappedSlug)}&per_page=100"
            : $"wp-json/wp/v2/categories?search={Uri.EscapeDataString(categoryName)}&per_page=100";

        var searchResponse = await client.GetAsync(searchUrl).ConfigureAwait(false);
        var searchBody = await searchResponse.Content.ReadAsStringAsync().ConfigureAwait(false);
        if (!searchResponse.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Category lookup failed: {(int)searchResponse.StatusCode} - {searchBody}");
        }

        using var searchJson = JsonDocument.Parse(searchBody);
        foreach (var category in searchJson.RootElement.EnumerateArray())
        {
            var name = category.TryGetProperty("name", out var nameEl) ? nameEl.GetString() : null;
            var slug = category.TryGetProperty("slug", out var slugEl) ? slugEl.GetString() : null;
            var id = category.TryGetProperty("id", out var idEl) ? idEl.GetInt32() : 0;
            var slugMatches = !string.IsNullOrWhiteSpace(mappedSlug) &&
                              !string.IsNullOrWhiteSpace(slug) &&
                              string.Equals(slug.Trim(), mappedSlug.Trim(), StringComparison.OrdinalIgnoreCase);
            var nameMatches = !string.IsNullOrWhiteSpace(name) &&
                              string.Equals(name.Trim(), categoryName.Trim(), StringComparison.OrdinalIgnoreCase);

            if ((slugMatches || nameMatches) && id > 0)
            {
                categoryCache[categoryName] = id;
                return id;
            }
        }

        if (!options.CreateMissingCategories)
        {
            return null;
        }

        var payload = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["name"] = categoryName
        });

        using var request = new HttpRequestMessage(HttpMethod.Post, "wp-json/wp/v2/categories")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };

        using var response = await client.SendAsync(request).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Category could not be created: {(int)response.StatusCode} - {body}");
        }

        using var json = JsonDocument.Parse(body);
        var createdId = json.RootElement.GetProperty("id").GetInt32();
        categoryCache[categoryName] = createdId;
        return createdId;
    }

    private static string? ResolveMappedCategorySlug(IReadOnlyDictionary<string, string> categoryMap, string categoryName)
    {
        if (categoryMap.Count == 0 || string.IsNullOrWhiteSpace(categoryName))
        {
            return null;
        }

        return categoryMap.TryGetValue(categoryName.Trim(), out var slug) ? slug : null;
    }

    private static async Task<List<int>> ResolveTagIdsAsync(HttpClient client, IEnumerable<string> tagNames, Dictionary<string, int> tagCache)
    {
        var result = new List<int>();

        foreach (var tagName in tagNames.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            if (tagCache.TryGetValue(tagName, out var cachedId))
            {
                result.Add(cachedId);
                continue;
            }

            var lookup = await client.GetAsync($"wp-json/wp/v2/tags?search={Uri.EscapeDataString(tagName)}&per_page=100").ConfigureAwait(false);
            var lookupBody = await lookup.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!lookup.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Tag lookup failed: {(int)lookup.StatusCode} - {lookupBody}");
            }

            using var lookupJson = JsonDocument.Parse(lookupBody);
            var existingId = lookupJson.RootElement.EnumerateArray()
                .Select(tag => new
                {
                    Name = tag.TryGetProperty("name", out var nameElement) ? nameElement.GetString() : null,
                    Id = tag.TryGetProperty("id", out var idElement) ? idElement.GetInt32() : 0
                })
                .FirstOrDefault(tag => !string.IsNullOrWhiteSpace(tag.Name) && string.Equals(tag.Name.Trim(), tagName.Trim(), StringComparison.OrdinalIgnoreCase) && tag.Id > 0)
                ?.Id ?? 0;

            if (existingId == 0)
            {
                var createPayload = JsonSerializer.Serialize(new Dictionary<string, object?>
                {
                    ["name"] = tagName
                });

                using var createRequest = new HttpRequestMessage(HttpMethod.Post, "wp-json/wp/v2/tags")
                {
                    Content = new StringContent(createPayload, Encoding.UTF8, "application/json")
                };

                using var createResponse = await client.SendAsync(createRequest).ConfigureAwait(false);
                var createBody = await createResponse.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!createResponse.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException($"Tag could not be created: {(int)createResponse.StatusCode} - {createBody}");
                }

                using var createJson = JsonDocument.Parse(createBody);
                existingId = createJson.RootElement.GetProperty("id").GetInt32();
            }

            tagCache[tagName] = existingId;
            result.Add(existingId);
        }

        return result;
    }

    private static async Task<UploadedWordPressMedia?> UploadImageIfPresentAsync(HttpClient client, string imagePath, string? slug)
    {
        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
        {
            return null;
        }

        var fileName = BuildMediaFileName(imagePath, slug);
        var bytes = await File.ReadAllBytesAsync(imagePath).ConfigureAwait(false);

        using var request = new HttpRequestMessage(HttpMethod.Post, "wp-json/wp/v2/media");
        request.Content = new ByteArrayContent(bytes);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue(GetMediaType(fileName));
        request.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
        {
            FileName = fileName,
            FileNameStar = fileName
        };

        using var response = await client.SendAsync(request).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"WordPress media upload failed: {(int)response.StatusCode} - {body}");
        }

        using var json = JsonDocument.Parse(body);
        return new UploadedWordPressMedia
        {
            Id = json.RootElement.GetProperty("id").GetInt32(),
            Url = json.RootElement.TryGetProperty("source_url", out var sourceUrlElement) ? (sourceUrlElement.GetString() ?? string.Empty) : string.Empty
        };
    }

    private static string BuildMediaFileName(string imagePath, string? slug)
    {
        var extension = System.IO.Path.GetExtension(imagePath);
        if (string.IsNullOrWhiteSpace(slug))
        {
            return System.IO.Path.GetFileName(imagePath);
        }

        return $"{slug.Trim()}{extension}";
    }

    private static async Task<UploadedWordPressPost> UpsertPostAsync(HttpClient client, WordPressPublishOptions options, WordPressPublishItem item, ParsedArticleDocument article, int? categoryId, IReadOnlyCollection<int> tagIds, int? featuredMediaId)
    {
        var normalizedTitle = ToWordPressTitleCase(!string.IsNullOrWhiteSpace(article.Title) ? article.Title : item.Topic);

        var payload = new Dictionary<string, object?>
        {
            ["title"] = normalizedTitle,
            ["content"] = article.Content,
            ["status"] = options.Status,
            ["date"] = item.PublishDate.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
        };

        var slug = !string.IsNullOrWhiteSpace(article.Slug) ? article.Slug : item.Slug;
        if (!string.IsNullOrWhiteSpace(slug))
        {
            payload["slug"] = slug;
        }

        if (options.AuthorId.HasValue)
        {
            payload["author"] = options.AuthorId.Value;
        }

        if (categoryId.HasValue)
        {
            payload["categories"] = new[] { categoryId.Value };
        }

        if (tagIds.Count > 0)
        {
            payload["tags"] = tagIds.ToArray();
        }

        if (featuredMediaId.HasValue)
        {
            payload["featured_media"] = featuredMediaId.Value;
        }

        var endpoint = !string.IsNullOrWhiteSpace(item.WpPostId) && int.TryParse(item.WpPostId, out var existingId)
            ? $"wp-json/wp/v2/posts/{existingId}"
            : "wp-json/wp/v2/posts";

        using var request = new HttpRequestMessage(!string.IsNullOrWhiteSpace(item.WpPostId) ? HttpMethod.Post : HttpMethod.Post, endpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };

        using var response = await client.SendAsync(request).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"WordPress post request failed: {(int)response.StatusCode} - {body}");
        }

        using var json = JsonDocument.Parse(body);
        return new UploadedWordPressPost
        {
            Id = json.RootElement.GetProperty("id").GetInt32(),
            Url = json.RootElement.TryGetProperty("link", out var linkElement) ? (linkElement.GetString() ?? string.Empty) : string.Empty
        };
    }

    private static string ToWordPressTitleCase(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var parts = value.Trim()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        for (var i = 0; i < parts.Length; i++)
        {
            parts[i] = NormalizeTitleToken(parts[i], i == 0, i == parts.Length - 1);
        }

        return string.Join(' ', parts);
    }

    private static string NormalizeTitleToken(string token, bool isFirstWord, bool isLastWord)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return string.Empty;
        }

        var start = 0;
        while (start < token.Length && !char.IsLetterOrDigit(token[start]))
        {
            start++;
        }

        var end = token.Length - 1;
        while (end >= start && !char.IsLetterOrDigit(token[end]))
        {
            end--;
        }

        if (start > end)
        {
            return token;
        }

        var prefix = token[..start];
        var suffix = token[(end + 1)..];
        var core = token[start..(end + 1)];

        if (LooksLikeAcronym(core))
        {
            return $"{prefix}{core}{suffix}";
        }

        var normalizedCore = NormalizeCompoundWord(core, isFirstWord, isLastWord);
        return $"{prefix}{normalizedCore}{suffix}";
    }

    private static string NormalizeCompoundWord(string value, bool isFirstWord, bool isLastWord)
    {
        var builder = new StringBuilder(value.Length);
        var segmentStart = 0;

        for (var i = 0; i <= value.Length; i++)
        {
            var isDelimiter = i == value.Length || value[i] is '-' or '/' or '|' or '&';
            if (!isDelimiter)
            {
                continue;
            }

            if (i > segmentStart)
            {
                var segment = value[segmentStart..i];
                builder.Append(NormalizeSingleWord(segment, isFirstWord && segmentStart == 0, isLastWord && i == value.Length));
            }

            if (i < value.Length)
            {
                builder.Append(value[i]);
            }

            segmentStart = i + 1;
        }

        return builder.ToString();
    }

    private static string NormalizeSingleWord(string value, bool isFirstWord, bool isLastWord)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var lowered = value.ToLower(WordPressTitleCulture);
        if (!isFirstWord && !isLastWord && LowercaseTitleWords.Contains(lowered))
        {
            return lowered;
        }

        return char.ToUpper(lowered[0], WordPressTitleCulture) + lowered[1..];
    }

    private static bool LooksLikeAcronym(string value)
    {
        var hasLetter = false;

        foreach (var character in value)
        {
            if (!char.IsLetter(character))
            {
                continue;
            }

            hasLetter = true;
            if (!char.IsUpper(character))
            {
                return false;
            }
        }

        return hasLetter && value.Length <= 5;
    }

    private static bool TryParsePublishDate(string rawValue, out DateTime publishDate)
    {
        return DateTime.TryParseExact(rawValue,
                   new[] { "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd", "yyyy/MM/dd", "dd.MM.yyyy", "dd/MM/yyyy" },
                   CultureInfo.InvariantCulture,
                   DateTimeStyles.None,
                   out publishDate) ||
               DateTime.TryParse(rawValue, CultureInfo.InvariantCulture, DateTimeStyles.None, out publishDate);
    }

    private static string? NormalizeDateFilter(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (DateTime.TryParseExact(value,
                new[] { "yyyy-MM-dd", "yyyy/MM/dd", "dd.MM.yyyy", "dd/MM/yyyy" },
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate))
        {
            return parsedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDate))
        {
            return parsedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        throw new ArgumentException($"Invalid --date value '{value}'. Expected formats like 2026-03-10.");
    }

    private static string ToRelativePath(string baseDirectory, string fullPath)
    {
        return System.IO.Path.GetRelativePath(baseDirectory, fullPath);
    }

    private static string GetMediaType(string fileName)
    {
        return System.IO.Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".jpg" => "image/jpeg",
            ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };
    }

    private static bool MatchesArticleFilter(string? articleFileFilter, string articlePath, string csvDirectory)
    {
        if (string.IsNullOrWhiteSpace(articleFileFilter))
        {
            return true;
        }

        var articleFullPath = System.IO.Path.GetFullPath(articlePath);
        var candidates = BuildFilterCandidates(articleFileFilter, csvDirectory);

        return candidates.Any(candidate =>
            string.Equals(articleFullPath, candidate, StringComparison.OrdinalIgnoreCase));
    }

    private static IReadOnlyCollection<string> BuildFilterCandidates(string articleFileFilter, string csvDirectory)
    {
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (System.IO.Path.IsPathRooted(articleFileFilter))
        {
            candidates.Add(System.IO.Path.GetFullPath(articleFileFilter));
            return candidates;
        }

        var csvParentDirectory = System.IO.Path.GetDirectoryName(csvDirectory) ?? csvDirectory;
        candidates.Add(System.IO.Path.GetFullPath(System.IO.Path.Combine(csvDirectory, articleFileFilter)));
        candidates.Add(System.IO.Path.GetFullPath(System.IO.Path.Combine(csvParentDirectory, articleFileFilter)));
        candidates.Add(System.IO.Path.GetFullPath(articleFileFilter));

        return candidates;
    }

    private sealed class WordPressPublishItem
    {
        public PublishListCsvRow Row { get; set; } = null!;
        public DateTime PublishDate { get; set; }
        public string PublishDateRaw { get; set; } = string.Empty;
        public string Topic { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string ArticleFile { get; set; } = string.Empty;
        public string ImageFile { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string WpPostId { get; set; } = string.Empty;
    }

    private sealed class UploadedWordPressMedia
    {
        public int Id { get; init; }
        public string Url { get; init; } = string.Empty;
    }

    private sealed class UploadedWordPressPost
    {
        public int Id { get; init; }
        public string Url { get; init; } = string.Empty;
    }
}

public sealed class WordPressPublishOptions
{
    public string BaseUrl { get; init; } = string.Empty;
    public string Username { get; init; } = string.Empty;
    public string ApplicationPassword { get; init; } = string.Empty;
    public string Status { get; init; } = "future";
    public int? MaxCount { get; init; }
    public bool DryRun { get; init; }
    public bool Republish { get; init; }
    public bool CreateMissingCategories { get; init; } = true;
    public int? AuthorId { get; init; }
    public string? PublishDateFilter { get; init; }
    public string? ArticleFileFilter { get; init; }
    public IReadOnlyDictionary<string, string> CategoryMap { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(BaseUrl))
        {
            throw new ArgumentException("WP_BASE_URL is not set.");
        }

        if (string.IsNullOrWhiteSpace(Username))
        {
            throw new ArgumentException("WP_USERNAME is not set.");
        }

        if (string.IsNullOrWhiteSpace(ApplicationPassword))
        {
            throw new ArgumentException("WP_APP_PASSWORD is not set.");
        }

        var normalizedStatus = (Status ?? string.Empty).Trim().ToLowerInvariant();
        if (normalizedStatus is not ("future" or "publish" or "draft"))
        {
            throw new ArgumentException("WordPress status must be one of: future, publish, draft.");
        }
    }
}
