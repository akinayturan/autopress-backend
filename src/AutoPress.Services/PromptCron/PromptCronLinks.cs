using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace AutoPress.Services.PromptCron;

internal sealed record PromptCronLinkCandidate(
    long Id,
    string Slug,
    string? TitleEn,
    string? TitleTr,
    string? TitlePt,
    IReadOnlyList<string> Categories,
    IReadOnlyList<string> Tags,
    bool HasTr,
    bool HasPt);

internal sealed record PromptCronLinkSelection(long Id, string? En, string? Tr, string? Pt);

internal static class PromptCronLinks
{
    internal const int MaxLinks = 3;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly Regex TokenRegex = new(@"[\p{L}\p{N}]+", RegexOptions.NonBacktracking);
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "and", "for", "with", "that", "this", "from", "into", "over", "under", "about", "after", "before",
        "been", "were", "are", "was", "its", "their", "they", "them", "then", "than", "how", "why", "what", "when",
        "where", "who", "which", "not", "but", "you", "your", "our", "out", "all", "can", "has", "have", "had",
        "will", "would", "could", "should", "one", "two", "old", "new", "bir", "ve", "için", "ile", "bu", "da", "de"
    };

    internal static string Url(string locale, string slug)
    {
        var safe = Uri.EscapeDataString(slug);
        return locale switch
        {
            "tr" => $"/tr/{safe}",
            "pt" => $"/pt/{safe}",
            _ => $"/{safe}"
        };
    }

    internal static bool HasContent(PromptCronLinkCandidate candidate, string locale) => locale switch
    {
        "tr" => candidate.HasTr,
        "pt" => candidate.HasPt,
        _ => true
    };

    internal static bool HasLinks(string? body) =>
        body is not null && (body.Contains("<a ", StringComparison.Ordinal) || body.Contains("<a>", StringComparison.Ordinal));

    internal static HashSet<string> Tokens(string? text)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(text)) return set;
        foreach (Match match in TokenRegex.Matches(text))
        {
            var word = match.Value.ToLowerInvariant();
            if (word.Length >= 3 && !StopWords.Contains(word)) set.Add(word);
        }
        return set;
    }

    /// <summary>
    /// Parse the model's link selection. Invalid JSON or unknown shapes yield no links instead of failing the article.
    /// </summary>
    internal static IReadOnlyList<PromptCronLinkSelection> ParseSelections(string text)
    {
        var value = text.Trim();
        if (value.StartsWith("```json", StringComparison.OrdinalIgnoreCase) && value.EndsWith("```", StringComparison.Ordinal))
            value = value[7..^3].Trim();
        if (value.Length == 0) return [];
        try
        {
            List<RawSelection>? raw;
            if (value.StartsWith('['))
            {
                raw = JsonSerializer.Deserialize<List<RawSelection>>(value, Json);
            }
            else
            {
                raw = JsonSerializer.Deserialize<RawEnvelope>(value, Json)?.Links;
            }
            if (raw is null) return [];
            return raw.Where(item => item is not null).Select(item => new PromptCronLinkSelection(
                item!.Id, item.Anchors?.En, item.Anchors?.Tr, item.Anchors?.Pt)).ToList();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>
    /// Insert at most <see cref="MaxLinks"/> links into a single locale body. Only verified candidate ids are accepted;
    /// self-links, duplicates, missing anchors, anchors in headings, and targets without that language's content are skipped.
    /// </summary>
    internal static PromptCronText Apply(PromptCronText article, string locale,
        IReadOnlyDictionary<long, PromptCronLinkCandidate> verified,
        IReadOnlyList<PromptCronLinkSelection> selections,
        string? selfSlug)
    {
        if (selections.Count == 0 || string.IsNullOrEmpty(article.Body)) return article;

        var body = article.Body;
        var usedIds = new HashSet<long>();
        var spans = new List<(int Start, int Length, string Href)>();

        foreach (var selection in selections)
        {
            if (spans.Count >= MaxLinks) break;
            if (!verified.TryGetValue(selection.Id, out var candidate)) continue;
            if (usedIds.Contains(candidate.Id)) continue;
            if (!string.IsNullOrEmpty(selfSlug) && string.Equals(candidate.Slug, selfSlug, StringComparison.OrdinalIgnoreCase)) continue;
            if (!HasContent(candidate, locale)) continue;

            var anchor = (locale switch { "tr" => selection.Tr, "pt" => selection.Pt, _ => selection.En })?.Trim();
            if (string.IsNullOrEmpty(anchor) || anchor.Length < 3) continue;
            if (anchor.Contains('<') || anchor.Contains('>')) continue;

            var index = body.IndexOf(anchor, StringComparison.Ordinal);
            if (index < 0) index = body.IndexOf(anchor, StringComparison.OrdinalIgnoreCase);
            if (index < 0) continue;
            if (IsInsideTag(body, index) || IsInsideHeading(body, index)) continue;
            if (spans.Any(span => index < span.Start + span.Length && span.Start < index + anchor.Length)) continue;

            spans.Add((index, anchor.Length, Url(locale, candidate.Slug)));
            usedIds.Add(candidate.Id);
        }

        if (spans.Count == 0) return article;

        var result = body;
        foreach (var span in spans.OrderByDescending(span => span.Start))
        {
            var anchor = body.Substring(span.Start, span.Length);
            result = result[..span.Start] + $"<a href=\"{span.Href}\">{anchor}</a>" + result[(span.Start + span.Length)..];
        }
        return article with { Body = result };
    }

    private static bool IsInsideTag(string body, int index)
    {
        var open = body.LastIndexOf('<', index);
        var close = body.LastIndexOf('>', index);
        return open > close;
    }

    private static bool IsInsideHeading(string body, int index)
    {
        var open = body.LastIndexOf("<h3", index, StringComparison.Ordinal);
        var close = body.LastIndexOf("</h3", index, StringComparison.Ordinal);
        return open > close;
    }

    private sealed record RawSelection(
        [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long Id,
        RawAnchors? Anchors);

    private sealed record RawAnchors(string? En, string? Tr, string? Pt);

    private sealed record RawEnvelope(List<RawSelection>? Links);
}
