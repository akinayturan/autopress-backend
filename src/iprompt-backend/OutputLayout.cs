using System.Globalization;

namespace EskipanoPromptGenerator;

internal static class OutputLayout
{
    public const string DefaultFilesDirectoryName = "files";
    public const string DefaultArticlesDirectoryName = DefaultFilesDirectoryName;
    public const string DefaultImagesDirectoryName = DefaultFilesDirectoryName;

    public static string ResolveOutputDirectoryFromPublishList(string publishListCsvPath, string outputDirectory)
    {
        if (string.IsNullOrWhiteSpace(outputDirectory))
        {
            throw new ArgumentException("Output directory cannot be empty.", nameof(outputDirectory));
        }

        if (Path.IsPathRooted(outputDirectory))
        {
            return outputDirectory;
        }

        var csvDirectory = Path.GetDirectoryName(Path.GetFullPath(publishListCsvPath)) ?? Directory.GetCurrentDirectory();
        return Path.GetFullPath(Path.Combine(csvDirectory, outputDirectory));
    }

    public static string ResolveCombinedCsvOutputPath(string resolvedSourceCsvPath, string finalPromptsOutputDirectory, string combinedCsvFileName)
    {
        var fallbackName = "prompts_publish_list.csv";
        if (string.IsNullOrWhiteSpace(combinedCsvFileName))
        {
            return Path.Combine(finalPromptsOutputDirectory, fallbackName);
        }

        if (Path.IsPathRooted(combinedCsvFileName))
        {
            return combinedCsvFileName;
        }

        if (Path.GetDirectoryName(combinedCsvFileName) is { Length: > 0 })
        {
            var sourceCsvDirectory = Path.GetDirectoryName(resolvedSourceCsvPath) ?? Directory.GetCurrentDirectory();
            var sourceCsvParent = Path.GetDirectoryName(sourceCsvDirectory) ?? sourceCsvDirectory;
            return Path.GetFullPath(Path.Combine(sourceCsvParent, combinedCsvFileName));
        }

        return Path.Combine(finalPromptsOutputDirectory, Path.GetFileName(combinedCsvFileName));
    }

    public static string BuildArticleFileName(int index)
    {
        return $"article-{index}.txt";
    }

    public static string BuildPromptFileName(int index)
    {
        return $"prompt-{index}.txt";
    }

    public static string BuildImageFileStem(int index)
    {
        return $"image-{index}";
    }

    public static string BuildImageFileName(int index, string extension = ".png")
    {
        return $"{BuildImageFileStem(index)}{extension}";
    }

    public static string BuildDateFolder(DateTime publishDate)
    {
        return publishDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
