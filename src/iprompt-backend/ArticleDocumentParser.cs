using System.Text;

namespace EskipanoPromptGenerator;

internal static class ArticleDocumentParser
{
    public static ParsedArticleDocument Parse(string content)
    {
        var normalized = content.Replace("\r\n", "\n");
        var pinterest = ExtractPinterestPin(normalized);
        var twitterThread = ExtractTwitterThread(normalized);
        var instagramPost = ExtractInstagramPost(normalized);

        return new ParsedArticleDocument
        {
            Title = ExtractFirstH1(normalized),
            Slug = ExtractSectionValue(normalized, "SEO Slug", "SEO SLUG", "14 - SEO SLUG", "SEO Slug (English)"),
            Tags = ExtractSectionValue(normalized, "SEO Tags", "SEO TAGS", "8 - ETİKETLER", "ETİKETLER", "ETIKETLER", "Tags")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList(),
            ImagePrompt = ExtractSectionValue(normalized, "13 - GÖRSEL PROMPT", "GÖRSEL PROMPT", "GORSEL PROMPT", "Image Prompt"),
            Content = ExtractPublishBody(normalized),
            Pinterest = pinterest,
            TwitterThread = twitterThread,
            Instagram = instagramPost
        };
    }

    private static string ExtractFirstH1(string content)
    {
        return content
            .Split('\n')
            .Select(x => x.Trim())
            .FirstOrDefault(x => x.StartsWith("# ", StringComparison.Ordinal))
            ?.Substring(2)
            .Trim() ?? string.Empty;
    }

    private static string ExtractSectionValue(string content, params string[] sectionNames)
    {
        var lines = content.Split('\n');
        var normalizedNames = sectionNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(NormalizeHeading)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (!line.StartsWith("# ", StringComparison.Ordinal))
            {
                continue;
            }

            if (!normalizedNames.Contains(NormalizeHeading(line[2..])))
            {
                continue;
            }

            var builder = new StringBuilder();
            for (var j = i + 1; j < lines.Length; j++)
            {
                var candidate = lines[j].Trim();
                if (candidate == "---")
                {
                    if (builder.Length == 0)
                    {
                        continue;
                    }

                    break;
                }

                if (candidate.StartsWith("# ", StringComparison.Ordinal))
                {
                    break;
                }

                if (string.IsNullOrWhiteSpace(candidate) && builder.Length == 0)
                {
                    continue;
                }

                if (builder.Length > 0)
                {
                    builder.AppendLine();
                }

                builder.Append(lines[j].TrimEnd());
            }

            return builder.ToString().Trim();
        }

        return string.Empty;
    }

    private static string NormalizeHeading(string value)
    {
        var chars = value
            .Where(char.IsLetterOrDigit)
            .Select(c => char.ToLowerInvariant(c))
            .ToArray();

        return new string(chars);
    }

    private static string ExtractPublishBody(string content)
    {
        var lines = content.Split('\n');
        var builder = new StringBuilder();
        var started = false;
        var skippedFirstSeparatorAfterH1 = false;

        foreach (var rawLine in lines)
        {
            var trimmed = rawLine.Trim();

            if (!started)
            {
                if (trimmed.StartsWith("# ", StringComparison.Ordinal))
                {
                    started = true;
                    continue;
                }
            }

            if (!started)
            {
                continue;
            }

            if (IsPinterestSectionHeading(trimmed))
            {
                break;
            }

            if (trimmed.StartsWith("## ", StringComparison.Ordinal))
            {
                builder.AppendLine($"<h2>{trimmed[3..].Trim()}</h2>");
                continue;
            }

            if (trimmed == "---")
            {
                if (!skippedFirstSeparatorAfterH1)
                {
                    skippedFirstSeparatorAfterH1 = true;
                    continue;
                }

                builder.AppendLine("<hr />");
                continue;
            }

            builder.AppendLine(rawLine);
        }

        return builder.ToString().Trim();
    }

    private static bool IsPinterestSectionHeading(string line)
    {
        if (!line.StartsWith("# ", StringComparison.Ordinal))
        {
            return false;
        }

        var normalized = NormalizeHeading(line[2..]);
        return normalized is "pinterestpin" or "7pinterestpin";
    }

    private static ParsedPinterestPin ExtractPinterestPin(string content)
    {
        var section = ExtractSectionValue(content, "7 - PINTEREST PIN", "PINTEREST PIN");
        if (string.IsNullOrWhiteSpace(section))
        {
            return ParsedPinterestPin.Empty;
        }

        var result = new ParsedPinterestPin
        {
            Title = ExtractLabeledSectionValue(section, "Pin Title"),
            Description = ExtractLabeledSectionValue(section, "Pin Description"),
            AltText = ExtractLabeledSectionValue(section, "Alt Text"),
            Hashtags = ExtractLabeledSectionValue(section, "Hashtags")
        };

        return result with
        {
            Title = CleanupLabeledValue(result.Title),
            Description = CleanupLabeledValue(result.Description),
            AltText = CleanupLabeledValue(result.AltText),
            Hashtags = CleanupLabeledValue(result.Hashtags)
        };
    }

    private static string ExtractLabeledSectionValue(string sectionContent, string label)
    {
        var lines = sectionContent.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (!TryExtractLabeledValue(line, label, out var currentValue))
            {
                continue;
            }

            var builder = new StringBuilder(currentValue.Trim());
            for (var j = i + 1; j < lines.Length; j++)
            {
                var candidate = lines[j].Trim();
                if (string.IsNullOrWhiteSpace(candidate))
                {
                    if (builder.Length > 0)
                    {
                        break;
                    }

                    continue;
                }

                if (candidate.StartsWith("**", StringComparison.Ordinal) && candidate.Contains(':'))
                {
                    break;
                }

                if (builder.Length > 0)
                {
                    builder.Append(' ');
                }

                builder.Append(candidate);
            }

            return builder.ToString().Trim();
        }

        return string.Empty;
    }

    private static bool TryExtractLabeledValue(string line, string label, out string value)
    {
        value = string.Empty;
        var normalizedLabel = NormalizeHeading(label);
        var trimmedLine = line.Trim();
        var colonIndex = trimmedLine.IndexOf(':');
        if (colonIndex <= 0)
        {
            return false;
        }

        var rawLabel = trimmedLine[..colonIndex]
            .Trim()
            .Trim('*')
            .Trim();

        if (!string.Equals(NormalizeHeading(rawLabel), normalizedLabel, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        value = trimmedLine[(colonIndex + 1)..].Trim();
        return true;
    }

    private static string CleanupLabeledValue(string value)
    {
        return value
            .Trim()
            .Trim('*')
            .Trim();
    }

    private static ParsedTwitterThread ExtractTwitterThread(string content)
    {
        var section = ExtractSectionValue(content, "12 - TWITTER THREAD", "TWITTER THREAD", "X THREAD");
        if (string.IsNullOrWhiteSpace(section))
        {
            return ParsedTwitterThread.Empty;
        }

        var tweets = new List<string>();
        var lines = section.Split('\n');
        var builder = new StringBuilder();

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrWhiteSpace(line))
            {
                if (builder.Length > 0)
                {
                    builder.AppendLine();
                }

                continue;
            }

            if (IsThreadTweetLabel(line))
            {
                if (builder.Length > 0)
                {
                    tweets.Add(CleanupThreadTweet(builder.ToString()));
                    builder.Clear();
                }

                var afterColon = line[(line.IndexOf(':') + 1)..].Trim();
                if (!string.IsNullOrWhiteSpace(afterColon))
                {
                    builder.Append(afterColon);
                }

                continue;
            }

            if (builder.Length > 0)
            {
                if (builder[^1] != '\n')
                {
                    builder.Append(' ');
                }

                builder.Append(line);
            }
        }

        if (builder.Length > 0)
        {
            tweets.Add(CleanupThreadTweet(builder.ToString()));
        }

        return new ParsedTwitterThread
        {
            Tweets = tweets.Where(tweet => !string.IsNullOrWhiteSpace(tweet)).ToList()
        };
    }

    private static bool IsThreadTweetLabel(string line)
    {
        if (!line.StartsWith("**", StringComparison.Ordinal))
        {
            return false;
        }

        var label = line.Contains(':')
            ? line[..line.IndexOf(':')]
            : line;

        label = label.Trim('*', ' ');
        var normalized = NormalizeHeading(label);
        return normalized.StartsWith("tweet", StringComparison.OrdinalIgnoreCase);
    }

    private static string CleanupThreadTweet(string value)
    {
        var normalized = value.Replace("\r\n", "\n");
        var lines = normalized
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => !string.IsNullOrWhiteSpace(line));

        return string.Join(Environment.NewLine, lines).Trim();
    }

    private static ParsedInstagramPost ExtractInstagramPost(string content)
    {
        var section = ExtractSectionValue(content, "11 - INSTAGRAM CAROUSEL", "INSTAGRAM CAROUSEL", "INSTAGRAM POST");
        if (string.IsNullOrWhiteSpace(section))
        {
            return ParsedInstagramPost.Empty;
        }

        return new ParsedInstagramPost
        {
            Caption = CleanupLabeledValue(ExtractLabeledSectionValue(section, "Caption")),
            Hashtags = CleanupLabeledValue(ExtractLabeledSectionValue(section, "Hashtags"))
        };
    }
}

internal sealed class ParsedArticleDocument
{
    public string Title { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public List<string> Tags { get; init; } = new();
    public string ImagePrompt { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public ParsedPinterestPin Pinterest { get; init; } = ParsedPinterestPin.Empty;
    public ParsedTwitterThread TwitterThread { get; init; } = ParsedTwitterThread.Empty;
    public ParsedInstagramPost Instagram { get; init; } = ParsedInstagramPost.Empty;
}

internal sealed record ParsedPinterestPin
{
    public static ParsedPinterestPin Empty { get; } = new();

    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string AltText { get; init; } = string.Empty;
    public string Hashtags { get; init; } = string.Empty;
}

internal sealed record ParsedTwitterThread
{
    public static ParsedTwitterThread Empty { get; } = new();

    public List<string> Tweets { get; init; } = new();
}

internal sealed record ParsedInstagramPost
{
    public static ParsedInstagramPost Empty { get; } = new();

    public string Caption { get; init; } = string.Empty;
    public string Hashtags { get; init; } = string.Empty;
}
