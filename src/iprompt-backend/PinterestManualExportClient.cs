using System.Globalization;
using System.Text;

namespace EskipanoPromptGenerator;

public sealed class PinterestManualExportClient
{
    public async Task<int> ExportAsync(string publishListCsvPath, string articlesDirectory, PinterestManualExportOptions options)
    {
        if (string.IsNullOrWhiteSpace(publishListCsvPath))
        {
            throw new ArgumentException("Publish list CSV path cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(articlesDirectory))
        {
            throw new ArgumentException("Articles directory cannot be empty.");
        }

        var document = PublishListCsvDocument.Load(publishListCsvPath);
        document.EnsureColumn("Article_File");
        document.EnsureColumn("Image_File");
        document.EnsureColumn("Wp_Image_Url");
        document.EnsureColumn("Wp_Post_Url");
        document.EnsureColumn("Slug");

        var csvDirectory = Path.GetDirectoryName(Path.GetFullPath(publishListCsvPath)) ?? Directory.GetCurrentDirectory();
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

        var exportedCount = 0;
        var dateCounters = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var rowsByDirectory = new Dictionary<string, List<ManualExportRow>>(StringComparer.OrdinalIgnoreCase);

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

            var articleContent = await File.ReadAllTextAsync(articlePath, Encoding.UTF8).ConfigureAwait(false);
            var article = ArticleDocumentParser.Parse(articleContent);
            var metadata = ResolvePinMetadata(item, article);
            if (!metadata.IsValid)
            {
                Console.WriteLine($"Skipped: Pinterest metadata is incomplete | {item.Topic}");
                continue;
            }

            var board = ResolveBoardLabel(item, options);
            var link = ResolvePinLink(item, article, options);
            var articleDirectory = Path.GetDirectoryName(articlePath) ?? csvDirectory;
            var manualPath = Path.Combine(articleDirectory, BuildManualFileName(articlePath, exportedCount + 1));

            var manualContent = BuildManualText(board, imagePath, metadata, link, articlePath);
            await File.WriteAllTextAsync(manualPath, manualContent, Encoding.UTF8).ConfigureAwait(false);

            if (!rowsByDirectory.TryGetValue(articleDirectory, out var exportRows))
            {
                exportRows = new List<ManualExportRow>();
                rowsByDirectory[articleDirectory] = exportRows;
            }

            exportRows.Add(new ManualExportRow
            {
                Topic = item.Topic,
                Category = item.Category,
                Board = board,
                ImagePath = imagePath,
                WpImageUrl = item.WpImageUrl,
                Title = metadata.Title,
                Description = metadata.Description,
                Keywords = BuildKeywords(metadata.Hashtags, article.Tags),
                Link = link,
                ArticlePath = articlePath,
                ManualPath = manualPath,
                PublishDate = item.PublishDate
            });

            Console.WriteLine($"Prepared: {Path.GetFileName(manualPath)} | {item.Topic}");
            exportedCount++;
        }

        foreach (var (directory, exportRows) in rowsByDirectory)
        {
            var csvPath = Path.Combine(directory, "pinterest.csv");
            await File.WriteAllTextAsync(csvPath, BuildCsv(exportRows), Encoding.UTF8).ConfigureAwait(false);
        }

        return exportedCount;
    }

    private static string BuildManualText(string board, string imagePath, PinMetadata metadata, string link, string articlePath)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"Board: {board}");
        builder.AppendLine($"Image: {imagePath}");
        builder.AppendLine($"Title: {metadata.Title}");
        builder.AppendLine("Description:");
        builder.AppendLine(metadata.Description);

        if (!string.IsNullOrWhiteSpace(metadata.Hashtags))
        {
            builder.AppendLine();
            builder.AppendLine("Hashtags:");
            builder.AppendLine(metadata.Hashtags);
        }

        builder.AppendLine();
        builder.AppendLine($"Link: {link}");
        builder.AppendLine($"Article: {articlePath}");
        return builder.ToString().TrimEnd() + Environment.NewLine;
    }

    private static string BuildCsv(IEnumerable<ManualExportRow> rows)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Title,Media URL,Pinterest board,Thumbnail,Description,Link,Publish date,Keywords");
        foreach (var row in rows)
        {
            builder.AppendLine(string.Join(',',
                EscapeCsv(row.Title),
                EscapeCsv(BuildMediaUrl(row)),
                EscapeCsv(row.Board),
                EscapeCsv(string.Empty),
                EscapeCsv(row.Description),
                EscapeCsv(row.Link),
                EscapeCsv(row.PublishDate.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)),
                EscapeCsv(row.Keywords)));
        }

        return builder.ToString();
    }

    private static string BuildMediaUrl(ManualExportRow row)
    {
        if (!string.IsNullOrWhiteSpace(row.WpImageUrl))
        {
            return row.WpImageUrl.Trim();
        }

        if (string.IsNullOrWhiteSpace(row.ImagePath))
        {
            return string.Empty;
        }

        if (row.ImagePath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            row.ImagePath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return row.ImagePath;
        }

        if (string.IsNullOrWhiteSpace(row.Link) || !Uri.TryCreate(row.Link, UriKind.Absolute, out var postUri))
        {
            return Path.GetFileName(row.ImagePath);
        }

        var slug = postUri.AbsolutePath.Trim('/').Split('/').LastOrDefault();
        if (string.IsNullOrWhiteSpace(slug))
        {
            return Path.GetFileName(row.ImagePath);
        }

        var imageExtension = Path.GetExtension(row.ImagePath);
        if (string.IsNullOrWhiteSpace(imageExtension))
        {
            imageExtension = ".jpg";
        }

        var baseUrl = $"{postUri.Scheme}://{postUri.Host}";
        return $"{baseUrl}/wp-content/uploads/{row.PublishDate:yyyy/MM}/{slug}{imageExtension}";
    }

    private static string EscapeCsv(string value)
    {
        var safe = value ?? string.Empty;
        return $"\"{safe.Replace("\"", "\"\"")}\"";
    }

    private static string BuildManualFileName(string articlePath, int fallbackIndex)
    {
        var articleFileName = Path.GetFileNameWithoutExtension(articlePath);
        if (articleFileName.StartsWith("article-", StringComparison.OrdinalIgnoreCase))
        {
            return articleFileName.Replace("article-", "pinterest-", StringComparison.OrdinalIgnoreCase) + ".txt";
        }

        return $"pinterest-{fallbackIndex}.txt";
    }

    private static List<PinterestManualItem> ReadRows(PublishListCsvDocument document)
    {
        var rows = new List<PinterestManualItem>();
        foreach (var row in document.Rows)
        {
            var publishDateRaw = row.GetValue(document, "Yayin_Tarihi", "PublicationDate", "date", "publishdate");
            var topic = row.GetValue(document, "Konu_Basligi", "Topic", "Subject");
            var category = row.GetValue(document, "Kategori", "Category");
            if (!TryParsePublishDate(publishDateRaw, out var publishDate) || string.IsNullOrWhiteSpace(topic))
            {
                continue;
            }

            rows.Add(new PinterestManualItem
            {
                Row = row,
                PublishDate = publishDate,
                Topic = topic,
                Category = category,
                ArticleFile = row.GetValue(document, "Article_File", "ArticleFile"),
                ImageFile = row.GetValue(document, "Image_File", "ImageFile"),
                WpImageUrl = row.GetValue(document, "Wp_Image_Url", "WpImageUrl"),
                Slug = row.GetValue(document, "Slug"),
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

    private static string ResolveArticlePath(PinterestManualItem item, string csvDirectory, string articlesDirectory, Dictionary<string, int> dateCounters)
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

    private static string ResolveImagePath(PinterestManualItem item, string csvDirectory, string articlePath)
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

    private static PinMetadata ResolvePinMetadata(PinterestManualItem item, ParsedArticleDocument article)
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

    private static string ResolveBoardLabel(PinterestManualItem item, PinterestManualExportOptions options)
    {
        if (!string.IsNullOrWhiteSpace(item.Category))
        {
            if (options.BoardMap.TryGetValue(item.Category, out var mappedBoard) && !string.IsNullOrWhiteSpace(mappedBoard))
            {
                return mappedBoard;
            }

            return item.Category;
        }

        return options.DefaultBoardLabel;
    }

    private static string ResolvePinLink(PinterestManualItem item, ParsedArticleDocument article, PinterestManualExportOptions options)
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

    private static string BuildKeywords(string hashtags, IReadOnlyCollection<string> tags)
    {
        var values = new List<string>();
        if (!string.IsNullOrWhiteSpace(hashtags))
        {
            values.AddRange(
                hashtags
                    .Split(new[] { ' ', ',', ';', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(value => value.Trim())
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .Select(value => value.TrimStart('#'))
                    .Where(value => !string.IsNullOrWhiteSpace(value)));
        }

        if (tags.Count > 0)
        {
            values.AddRange(tags.Where(tag => !string.IsNullOrWhiteSpace(tag)).Select(tag => tag.Trim()));
        }

        return string.Join(',',
            values
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(10));
    }

    private sealed class PinterestManualItem
    {
        public PublishListCsvRow Row { get; set; } = null!;
        public DateTime PublishDate { get; set; }
        public string Topic { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string ArticleFile { get; set; } = string.Empty;
        public string ImageFile { get; set; } = string.Empty;
        public string WpImageUrl { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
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

    private sealed class ManualExportRow
    {
        public string Topic { get; init; } = string.Empty;
        public string Category { get; init; } = string.Empty;
        public string Board { get; init; } = string.Empty;
        public string ImagePath { get; init; } = string.Empty;
        public string WpImageUrl { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public string Keywords { get; init; } = string.Empty;
        public string Link { get; init; } = string.Empty;
        public string ArticlePath { get; init; } = string.Empty;
        public string ManualPath { get; init; } = string.Empty;
        public DateTime PublishDate { get; init; }
    }
}

public sealed class PinterestManualExportOptions
{
    public string LinkBaseUrl { get; init; } = string.Empty;
    public string DefaultBoardLabel { get; init; } = string.Empty;
    public int? MaxCount { get; init; }
    public string? PublishDateFilter { get; init; }
    public string? ArticleFileFilter { get; init; }
    public IReadOnlyDictionary<string, string> BoardMap { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}
