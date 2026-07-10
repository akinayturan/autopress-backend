using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace EskipanoPromptGenerator;

public sealed class PromptGeneratorClient
{
    private const string DefaultCsvFile = "promt_special.csv";
    private const string DefaultPromptTemplateFile = "prompt.txt";

    public int GenerateFromCsv(string csvPath, string outputDirectory, string combinedCsvFileName = "prompts_publish_list.csv", string promptTemplateFile = DefaultPromptTemplateFile)
    {
        if (string.IsNullOrWhiteSpace(csvPath))
        {
            throw new ArgumentException("CSV file path cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(outputDirectory))
        {
            throw new ArgumentException("Output directory name cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(promptTemplateFile))
        {
            throw new ArgumentException("Prompt template path cannot be empty.");
        }

        var inputCsvPath = csvPath;
        var resolvedCsvPath = ResolveCsvPath(csvPath);
        if (resolvedCsvPath == null)
        {
            throw new FileNotFoundException(
                "CSV file was not found. Checked paths: " +
                $"{Environment.NewLine} - {Path.GetFullPath(inputCsvPath)}" +
                $"{Environment.NewLine} - {Path.Combine(Directory.GetCurrentDirectory(), inputCsvPath)}" +
                $"{Environment.NewLine} - {Path.Combine(Directory.GetCurrentDirectory(), DefaultCsvFile)}" +
                $"{Environment.NewLine} - {Path.Combine(AppContext.BaseDirectory, inputCsvPath)}" +
                $"{Environment.NewLine} - {Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", inputCsvPath))}");
        }

        var csvDirectory = Path.GetDirectoryName(resolvedCsvPath) ?? Directory.GetCurrentDirectory();
        var promptTemplate = LoadPromptTemplate(promptTemplateFile, csvDirectory);
        var csvDocument = PublishListCsvDocument.Load(resolvedCsvPath);

        if (csvDocument.Rows.Count == 0)
        {
            return 0;
        }

        var promptsByDate = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        var combinedRows = new List<CombinedPromptRow>();
        var dateCounters = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        if (!TryResolveInputColumns(csvDocument, out var dateColumnName, out var categoryColumnName, out var topicColumnName, out var publishTimeColumnName))
        {
            throw new InvalidOperationException("CSV header is not in the expected format. Expected columns similar to: Tarih,Kategori,Konu_Basligi or Yayin_Tarihi;Kategori;Konu_Basligi");
        }

        foreach (var row in csvDocument.Rows)
        {
            var tarih = row.GetValue(csvDocument, dateColumnName).Trim();
            var kategori = row.GetValue(csvDocument, categoryColumnName).Trim();
            var konu = row.GetValue(csvDocument, topicColumnName).Trim();
            var publishTime = !string.IsNullOrWhiteSpace(publishTimeColumnName)
                ? row.GetValue(csvDocument, publishTimeColumnName).Trim()
                : string.Empty;

            if (string.IsNullOrWhiteSpace(tarih) || string.IsNullOrWhiteSpace(konu))
            {
                continue;
            }

            var wpDate = BuildWordPressDate(tarih, publishTime, dateCounters);
            var prompt = GeneratePrompt(promptTemplate, tarih, kategori, konu);
            var promptIndex = promptsByDate.TryGetValue(tarih, out var existingBucket) ? existingBucket.Count + 1 : 1;
            var promptFilePath = Path.Combine(csvDirectory, outputDirectory, tarih, OutputLayout.BuildPromptFileName(promptIndex));

            if (!promptsByDate.TryGetValue(tarih, out var bucket))
            {
                bucket = new List<string>();
                promptsByDate[tarih] = bucket;
            }

            bucket.Add(prompt);
            combinedRows.Add(new CombinedPromptRow
            {
                PublicationDate = wpDate,
                Category = kategori,
                Topic = konu,
                PromptFile = Path.GetRelativePath(csvDirectory, promptFilePath)
            });
        }

        if (promptsByDate.Count == 0)
        {
            return 0;
        }

        var finalOutputDirectory = Path.Combine(csvDirectory, outputDirectory);
        Directory.CreateDirectory(finalOutputDirectory);

        foreach (var entry in promptsByDate.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            var dateFolder = Path.Combine(finalOutputDirectory, entry.Key);
            Directory.CreateDirectory(dateFolder);

            for (int i = 0; i < entry.Value.Count; i++)
            {
                var filePath = Path.Combine(dateFolder, OutputLayout.BuildPromptFileName(i + 1));
                File.WriteAllText(filePath, entry.Value[i], Encoding.UTF8);
            }
        }

        var combinedOutputPath = OutputLayout.ResolveCombinedCsvOutputPath(resolvedCsvPath, finalOutputDirectory, combinedCsvFileName);
        WriteCombinedCsv(combinedOutputPath, combinedRows);

        return promptsByDate.Values.Sum(x => x.Count);
    }

    private static string BuildWordPressDate(string rawDate, string? publishTime, Dictionary<string, int> dateCounters)
    {
        if (!DateTime.TryParseExact(
                rawDate,
                new[] { "yyyy-MM-dd", "yyyy/MM/dd", "dd.MM.yyyy", "dd/MM/yyyy" },
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate))
        {
            parsedDate = DateTime.Today;
        }

        var key = parsedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (TryParsePublishTime(publishTime, out var exactTime))
        {
            return parsedDate.Date.Add(exactTime).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        if (!dateCounters.TryGetValue(key, out var index))
        {
            index = 0;
        }

        var minutes = 9 * 60 + (index * 11) % (24 * 60);
        dateCounters[key] = index + 1;

        return parsedDate.Date.AddMinutes(minutes).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    private static bool TryParsePublishTime(string? rawValue, out TimeSpan time)
    {
        time = default;
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return false;
        }

        var normalized = rawValue.Trim();
        if (TimeSpan.TryParseExact(normalized, new[] { @"hh\:mm", @"h\:mm", @"hh\:mm\:ss", @"h\:mm\:ss" }, CultureInfo.InvariantCulture, out time))
        {
            return true;
        }

        if (DateTime.TryParseExact(normalized, new[] { "HH:mm", "H:mm", "HH:mm:ss", "H:mm:ss" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDateTime))
        {
            time = parsedDateTime.TimeOfDay;
            return true;
        }

        return false;
    }

    private static string LoadPromptTemplate(string templatePath, string csvDirectory)
    {
        var resolved = ResolveFilePath(templatePath, csvDirectory)
            ?? ResolveFilePath(DefaultPromptTemplateFile, csvDirectory)
            ?? throw new FileNotFoundException(
                "prompt.txt was not found. Checked paths: " +
                $"{Environment.NewLine} - {Path.Combine(Directory.GetCurrentDirectory(), templatePath)}" +
                $"{Environment.NewLine} - {Path.Combine(AppContext.BaseDirectory, templatePath)}" +
                $"{Environment.NewLine} - {Path.Combine(csvDirectory, templatePath)}" +
                $"{Environment.NewLine} - {Path.Combine(Directory.GetCurrentDirectory(), DefaultPromptTemplateFile)}" +
                $"{Environment.NewLine} - {Path.Combine(csvDirectory, DefaultPromptTemplateFile)}");

        return File.ReadAllText(resolved, Encoding.UTF8);
    }

    private static string? ResolveCsvPath(string csvPath)
    {
        if (string.IsNullOrWhiteSpace(csvPath))
        {
            return null;
        }

        return ResolveFilePath(csvPath, Directory.GetCurrentDirectory());
    }

    private static string? ResolveFilePath(string filePath, string baseDirectory)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return null;
        }

        var trimmedPath = TrimProjectFolderPrefix(filePath);
        var baseCandidates = new List<string>
        {
            AppContext.BaseDirectory,
            Path.Combine(AppContext.BaseDirectory, "..", "..", ".."),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."),
            Directory.GetCurrentDirectory(),
            baseDirectory
        };

        var candidates = new List<string> { filePath, Path.GetFullPath(filePath) };

        foreach (var candidateBase in baseCandidates)
        {
            candidates.Add(Path.Combine(candidateBase, filePath));
            if (!string.Equals(trimmedPath, filePath, StringComparison.OrdinalIgnoreCase))
            {
                candidates.Add(Path.Combine(candidateBase, trimmedPath));
            }
        }

        return candidates
            .Select(Path.GetFullPath)
            .FirstOrDefault(File.Exists);
    }

    private static string GeneratePrompt(string promptTemplate, string tarih, string kategori, string konu)
    {
        return promptTemplate
            .Replace("{KATEGORİ}", kategori)
            .Replace("{MAKALE KONUSU}", konu)
            .Replace("{MAKALE_KONUSU}", konu)
            .Replace("{TARIH}", tarih)
            .Replace("{TARiH}", tarih);
    }

    private static string TrimProjectFolderPrefix(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return filePath;
        }

        var normalized = filePath.Replace('\\', '/');
        const string prefix = "src/iprompt-backend/";
        const string rootPrefix = "src/";

        if (normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return normalized[prefix.Length..].Replace('/', Path.DirectorySeparatorChar);
        }

        if (normalized.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return normalized[rootPrefix.Length..].Replace('/', Path.DirectorySeparatorChar);
        }

        return filePath;
    }

    private static void WriteCombinedCsv(string outputPath, IEnumerable<CombinedPromptRow> rows)
    {
        var orderedRows = rows.OrderBy(r => r.PublicationDate, StringComparer.Ordinal).ToList();

        var sb = new StringBuilder();
        sb.AppendLine("Yayin_Tarihi,Kategori,Konu_Basligi,Prompt_File");
        foreach (var row in orderedRows)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsvField(row.PublicationDate),
                EscapeCsvField(row.Category),
                EscapeCsvField(row.Topic),
                EscapeCsvField(row.PromptFile)));
        }

        File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);
    }

    private static string EscapeCsvField(string value)
    {
        if (value == null)
        {
            return "\"\"";
        }

        var escaped = value.Replace("\"", "\"\"");
        return $"\"{escaped}\"";
    }

    private sealed class CombinedPromptRow
    {
        public string PublicationDate { get; set; } = "";
        public string Category { get; set; } = "";
        public string Topic { get; set; } = "";
        public string PromptFile { get; set; } = "";
    }

    private static bool TryResolveInputColumns(PublishListCsvDocument csvDocument, out string dateColumnName, out string categoryColumnName, out string topicColumnName, out string publishTimeColumnName)
    {
        dateColumnName = string.Empty;
        categoryColumnName = string.Empty;
        topicColumnName = string.Empty;
        publishTimeColumnName = string.Empty;

        var dateCandidates = new[] { "Tarih", "Yayin_Tarihi", "Yayın_Tarihi", "YayinTarihi", "Date" };
        var categoryCandidates = new[] { "Kategori", "Category" };
        var topicCandidates = new[] { "Konu_Basligi", "KonuBasligi", "Baslik", "Başlık", "Topic", "Title" };
        var publishTimeCandidates = new[] { "publish_time", "Publish_Time", "Yayin_Saati", "Yayın_Saati", "Saat", "Time" };

        foreach (var candidate in dateCandidates)
        {
            if (csvDocument.TryGetColumnIndex(candidate, out _))
            {
                dateColumnName = candidate;
                break;
            }
        }

        foreach (var candidate in categoryCandidates)
        {
            if (csvDocument.TryGetColumnIndex(candidate, out _))
            {
                categoryColumnName = candidate;
                break;
            }
        }

        foreach (var candidate in topicCandidates)
        {
            if (csvDocument.TryGetColumnIndex(candidate, out _))
            {
                topicColumnName = candidate;
                break;
            }
        }

        foreach (var candidate in publishTimeCandidates)
        {
            if (csvDocument.TryGetColumnIndex(candidate, out _))
            {
                publishTimeColumnName = candidate;
                break;
            }
        }

        return !string.IsNullOrWhiteSpace(dateColumnName)
            && !string.IsNullOrWhiteSpace(categoryColumnName)
            && !string.IsNullOrWhiteSpace(topicColumnName);
    }
}
