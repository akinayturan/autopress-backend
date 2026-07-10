using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EskipanoPromptGenerator;

public sealed class TwitterPublisherClient
{
    private const string SocialOutputFileName = "prompts_publish_social.csv";

    public async Task<int> PublishAsync(string publishListCsvPath, string articlesDirectory, TwitterPublishOptions options)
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
        document.EnsureColumn("Slug");
        document.EnsureColumn("Wp_Post_Url");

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
                var existingThreadId = existingSocialRow.GetValue(socialDocument!, "Twitter_Thread_Id", "TwitterThreadId");
                if (!string.IsNullOrWhiteSpace(existingThreadId))
                {
                    Console.WriteLine($"Skipped: already published in {SocialOutputFileName} | {item.Topic}");
                    continue;
                }
            }

            var articleContent = await File.ReadAllTextAsync(articlePath, Encoding.UTF8).ConfigureAwait(false);
            var article = ArticleDocumentParser.Parse(articleContent);
            var tweets = BuildThreadTweets(item, article, options);
            if (tweets.Count == 0)
            {
                Console.WriteLine($"Skipped: Twitter thread is empty | {item.Topic}");
                continue;
            }

            if (tweets.Any(tweet => tweet.Length > 280))
            {
                Console.WriteLine($"Skipped: one or more tweets exceed 280 characters | {item.Topic}");
                continue;
            }

            var relativeArticlePath = ToRelativePath(csvDirectory, articlePath);
            var socialLink = ResolveSocialLink(item, article, options);

            if (options.DryRun)
            {
                Console.WriteLine($"Dry-run: {item.Topic} | tweets={tweets.Count}");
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
            targetRow.SetValue(socialDocument, "Social_Link", socialLink);
            targetRow.SetValue(socialDocument, "Twitter_Thread_Text", string.Join("\n---\n", tweets));
            targetRow.SetValue(socialDocument, "Slug", item.Slug);

            try
            {
                var published = await PublishThreadAsync(httpClient!, options, tweets).ConfigureAwait(false);
                targetRow.SetValue(socialDocument, "Twitter_Thread_Id", published.RootTweetId);
                targetRow.SetValue(socialDocument, "Twitter_Thread_Ids", string.Join("|", published.TweetIds));
                targetRow.SetValue(socialDocument, "Twitter_Thread_Url", BuildTweetUrl(options.Username, published.RootTweetId));
                targetRow.SetValue(socialDocument, "Publish_Result", $"OK twitter {item.PublishDate}");

                Console.WriteLine($"Published: {published.TweetIds.Count} tweets | root={published.RootTweetId}");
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

    private static HttpClient CreateHttpClient(TwitterPublishOptions options)
    {
        var client = new HttpClient
        {
            BaseAddress = new Uri("https://api.x.com/2/", UriKind.Absolute),
            Timeout = TimeSpan.FromMinutes(2)
        };

        if (!string.IsNullOrWhiteSpace(options.BearerToken))
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.BearerToken);
        }

        return client;
    }

    private static void EnsureSocialColumns(PublishListCsvDocument? document)
    {
        if (document == null)
        {
            return;
        }

        document.EnsureColumn("Article_File");
        document.EnsureColumn("Twitter_Thread_Text");
        document.EnsureColumn("Twitter_Thread_Id");
        document.EnsureColumn("Twitter_Thread_Ids");
        document.EnsureColumn("Twitter_Thread_Url");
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

    private static List<TwitterPublishItem> ReadRows(PublishListCsvDocument document)
    {
        var rows = new List<TwitterPublishItem>();
        foreach (var row in document.Rows)
        {
            var publishDateRaw = row.GetValue(document, "Yayin_Tarihi", "PublicationDate", "date", "publishdate");
            var topic = row.GetValue(document, "Konu_Basligi", "Topic", "Subject");
            var category = row.GetValue(document, "Kategori", "Category");
            if (!TryParsePublishDate(publishDateRaw, out var publishDate) || string.IsNullOrWhiteSpace(topic))
            {
                continue;
            }

            rows.Add(new TwitterPublishItem
            {
                Row = row,
                PublishDate = publishDate,
                Topic = topic,
                Category = category,
                ArticleFile = row.GetValue(document, "Article_File", "ArticleFile"),
                Slug = row.GetValue(document, "Slug"),
                WpPostUrl = row.GetValue(document, "Wp_Post_Url", "WpPostUrl"),
                TwitterThreadText = row.GetValue(document, "Twitter_Thread_Text", "TwitterThreadText")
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

    private static string ResolveArticlePath(TwitterPublishItem item, string csvDirectory, string articlesDirectory, Dictionary<string, int> dateCounters)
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

    private static List<string> BuildThreadTweets(TwitterPublishItem item, ParsedArticleDocument article, TwitterPublishOptions options)
    {
        if (!string.IsNullOrWhiteSpace(item.TwitterThreadText))
        {
            return item.TwitterThreadText
                .Split(new[] { "\n---\n", "\r\n---\r\n" }, StringSplitOptions.RemoveEmptyEntries)
                .Select(tweet => tweet.Trim())
                .Where(tweet => !string.IsNullOrWhiteSpace(tweet))
                .ToList();
        }

        var tweets = article.TwitterThread.Tweets
            .Select(tweet => tweet.Trim())
            .Where(tweet => !string.IsNullOrWhiteSpace(tweet))
            .ToList();

        if (tweets.Count > 0 && !string.IsNullOrWhiteSpace(options.AppendLinkMode))
        {
            var link = ResolveSocialLink(item, article, options);
            if (!string.IsNullOrWhiteSpace(link))
            {
                if (string.Equals(options.AppendLinkMode, "last", StringComparison.OrdinalIgnoreCase))
                {
                    tweets[^1] = AppendLinkIfPossible(tweets[^1], link);
                }
                else if (string.Equals(options.AppendLinkMode, "first", StringComparison.OrdinalIgnoreCase))
                {
                    tweets[0] = AppendLinkIfPossible(tweets[0], link);
                }
            }
        }

        return tweets;
    }

    private static string AppendLinkIfPossible(string tweet, string link)
    {
        var combined = $"{tweet} {link}".Trim();
        return combined.Length <= 280 ? combined : tweet;
    }

    private static string ResolveSocialLink(TwitterPublishItem item, ParsedArticleDocument article, TwitterPublishOptions options)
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

    private static async Task<PublishedTwitterThread> PublishThreadAsync(HttpClient httpClient, TwitterPublishOptions options, IReadOnlyList<string> tweets)
    {
        var tweetIds = new List<string>();
        string? previousTweetId = null;

        foreach (var tweet in tweets)
        {
            var createdTweetId = await CreateTweetAsync(httpClient, options, tweet, previousTweetId).ConfigureAwait(false);
            tweetIds.Add(createdTweetId);
            previousTweetId = createdTweetId;
        }

        return new PublishedTwitterThread
        {
            RootTweetId = tweetIds[0],
            TweetIds = tweetIds
        };
    }

    private static async Task<string> CreateTweetAsync(HttpClient httpClient, TwitterPublishOptions options, string text, string? replyToTweetId)
    {
        var payload = new Dictionary<string, object?>
        {
            ["text"] = text
        };

        if (!string.IsNullOrWhiteSpace(replyToTweetId))
        {
            payload["reply"] = new Dictionary<string, string>
            {
                ["in_reply_to_tweet_id"] = replyToTweetId
            };
        }

        var payloadJson = JsonSerializer.Serialize(payload);
        using var request = new HttpRequestMessage(HttpMethod.Post, "tweets")
        {
            Content = new StringContent(payloadJson, Encoding.UTF8, "application/json")
        };

        if (string.IsNullOrWhiteSpace(options.BearerToken))
        {
            request.Headers.TryAddWithoutValidation("Authorization", BuildOAuthAuthorizationHeader(options, "POST", "https://api.x.com/2/tweets"));
        }

        using var response = await httpClient.SendAsync(request).ConfigureAwait(false);
        var responseBody = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"X API error: {(int)response.StatusCode} - {responseBody}");
        }

        using var document = JsonDocument.Parse(responseBody);
        var root = document.RootElement;
        if (!root.TryGetProperty("data", out var data) || !data.TryGetProperty("id", out var idElement))
        {
            throw new InvalidOperationException("X API returned success but did not include a tweet id.");
        }

        return idElement.GetString() ?? string.Empty;
    }

    private static string BuildOAuthAuthorizationHeader(TwitterPublishOptions options, string method, string url)
    {
        var oauthParameters = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["oauth_consumer_key"] = options.ApiKey,
            ["oauth_nonce"] = Guid.NewGuid().ToString("N"),
            ["oauth_signature_method"] = "HMAC-SHA1",
            ["oauth_timestamp"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
            ["oauth_token"] = options.AccessToken,
            ["oauth_version"] = "1.0"
        };

        var signatureBaseString = $"{method.ToUpperInvariant()}&{PercentEncode(url)}&{PercentEncode(string.Join("&", oauthParameters.Select(kvp => $"{PercentEncode(kvp.Key)}={PercentEncode(kvp.Value)}")))}";
        var signingKey = $"{PercentEncode(options.ApiSecret)}&{PercentEncode(options.AccessTokenSecret)}";

        using var hasher = new HMACSHA1(Encoding.ASCII.GetBytes(signingKey));
        var signatureBytes = hasher.ComputeHash(Encoding.ASCII.GetBytes(signatureBaseString));
        oauthParameters["oauth_signature"] = Convert.ToBase64String(signatureBytes);

        return "OAuth " + string.Join(", ", oauthParameters.Select(kvp => $"{PercentEncode(kvp.Key)}=\"{PercentEncode(kvp.Value)}\""));
    }

    private static string PercentEncode(string value)
    {
        return Uri.EscapeDataString(value ?? string.Empty)
            .Replace("+", "%20", StringComparison.Ordinal)
            .Replace("*", "%2A", StringComparison.Ordinal)
            .Replace("%7E", "~", StringComparison.Ordinal);
    }

    private static string BuildTweetUrl(string? username, string tweetId)
    {
        if (string.IsNullOrWhiteSpace(tweetId))
        {
            return string.Empty;
        }

        return !string.IsNullOrWhiteSpace(username)
            ? $"https://x.com/{username.Trim().Trim('/')}/status/{tweetId}"
            : $"https://x.com/i/web/status/{tweetId}";
    }

    private sealed class TwitterPublishItem
    {
        public PublishListCsvRow Row { get; set; } = null!;
        public DateTime PublishDate { get; set; }
        public string Topic { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string ArticleFile { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string WpPostUrl { get; set; } = string.Empty;
        public string TwitterThreadText { get; set; } = string.Empty;
    }

    private sealed class PublishedTwitterThread
    {
        public string RootTweetId { get; init; } = string.Empty;
        public List<string> TweetIds { get; init; } = new();
    }
}

public sealed class TwitterPublishOptions
{
    public string BearerToken { get; init; } = string.Empty;
    public string ApiKey { get; init; } = string.Empty;
    public string ApiSecret { get; init; } = string.Empty;
    public string AccessToken { get; init; } = string.Empty;
    public string AccessTokenSecret { get; init; } = string.Empty;
    public string Username { get; init; } = string.Empty;
    public string LinkBaseUrl { get; init; } = string.Empty;
    public string AppendLinkMode { get; init; } = "none";
    public int? MaxCount { get; init; }
    public bool DryRun { get; init; }
    public bool Republish { get; init; }
    public string? PublishDateFilter { get; init; }
    public string? ArticleFileFilter { get; init; }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(BearerToken))
        {
            if (string.IsNullOrWhiteSpace(ApiKey) ||
                string.IsNullOrWhiteSpace(ApiSecret) ||
                string.IsNullOrWhiteSpace(AccessToken) ||
                string.IsNullOrWhiteSpace(AccessTokenSecret))
            {
                throw new ArgumentException("Provide X_BEARER_TOKEN or all OAuth 1.0a credentials (X_API_KEY, X_API_SECRET, X_ACCESS_TOKEN, X_ACCESS_TOKEN_SECRET).");
            }
        }
    }
}
