using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AutoPress.Services.PromptCron;

internal sealed record PromptCronText(string Title, string Subtitle, string Body, string Structure, bool LinksProcessed = false);
internal sealed record PromptCronMetadata(
    string Slug,
    string SeoTitle,
    string SeoDescription,
    string SeoTitleTr,
    string SeoDescriptionTr,
    string SeoTitlePt,
    string SeoDescriptionPt,
    string ImagePrompt,
    string ImageAltText);

internal static class PromptCronArticle
{
    private static readonly Regex Blocks = new(@"\s*<(h1|h3|p)>([^<>]+)</(h1|h3|p)>", RegexOptions.NonBacktracking);
    private static readonly Regex Sections = new(@"^#[ \t]+(\d+)[ \t]*-[ \t]*", RegexOptions.Multiline | RegexOptions.NonBacktracking);
    private static readonly Regex Words = new(@"[\p{L}\p{N}]+", RegexOptions.NonBacktracking);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> EditorialSections = ["3", "4", "5", "13", "14"];

    internal static string Brief(string content, string? title, string? category)
    {
        var sections = Sections.Split(content);
        var guide = new List<string>();
        for (var index = 1; index + 1 < sections.Length; index += 2)
        {
            if (EditorialSections.Contains(sections[index])) guide.Add(sections[index + 1].Trim());
        }

        var rules = guide.Count == 0 ? EnglishBrief(content) : string.Join("\n\n", guide);
        return $"Topic: {title}\nCategory: {category}\n\n{rules}";
    }

    // The unnumbered editor template describes a single multilingual JSON response.
    // Cron handles translations, metadata and images separately and needs an HTML draft.
    private static string EnglishBrief(string content)
    {
        var lines = content.ReplaceLineEndings("\n").Split('\n');
        if (!lines.Any(line => line.Trim() == "OUTPUT FORMAT") ||
            !lines.Any(line => line.Trim() == "CORE WORKFLOW"))
            return content;

        var editorial = new List<string>();
        var include = true;
        foreach (var line in lines)
        {
            var heading = line.Trim();
            if (heading is "CORE WORKFLOW" or "SEO AND DISCOVERABILITY" or "TITLE AND SUBTITLE RULES"
                or "HTML RULES" or "IMAGE REQUIREMENTS" or "OUTPUT FORMAT" or "FINAL VALIDATION"
                || heading.StartsWith("STAGE 3 ", StringComparison.Ordinal)
                || heading.StartsWith("STAGE 4 ", StringComparison.Ordinal))
                include = false;
            else if (heading.StartsWith("STAGE 1 ", StringComparison.Ordinal)
                || heading == "PEOPLE-FIRST AND ORIGINALITY REQUIREMENTS")
                include = true;

            if (include)
                editorial.Add(line);
        }
        return string.Join("\n", editorial).Trim();
    }

    internal static PromptCronText Parse(string text, PromptCronText? source = null)
    {
        var value = text.Trim();
        var matches = Blocks.Matches(value);
        var end = 0;
        foreach (Match match in matches)
        {
            if (match.Index != end || match.Groups[1].Value != match.Groups[3].Value)
                throw Invalid("The article contains unexpected HTML.");
            end = match.Index + match.Length;
        }

        if (end != value.Length || matches.Count < 4 || matches[0].Groups[1].Value != "h1" || matches[1].Groups[1].Value != "p"
            || matches.Cast<Match>().Skip(2).Any(match => match.Groups[1].Value == "h1"))
            throw Invalid("The article must contain a title, subtitle and a complete body.");

        var title = WebUtility.HtmlDecode(matches[0].Groups[2].Value).Trim();
        var subtitle = WebUtility.HtmlDecode(matches[1].Groups[2].Value).Trim();
        var body = value[(matches[1].Index + matches[1].Length)..].Trim();
        var structure = string.Join(",", matches.Cast<Match>().Select(match => match.Groups[1].Value));
        var paragraphs = matches.Cast<Match>().Skip(2).Where(match => match.Groups[1].Value == "p")
            .Select(match => WebUtility.HtmlDecode(match.Groups[2].Value).Trim()).ToArray();
        if (title.Length is 0 or > 300 || subtitle.Length is 0 or > 500 || paragraphs.Length < 2
            || paragraphs.Any(string.IsNullOrWhiteSpace) || paragraphs.Distinct(StringComparer.OrdinalIgnoreCase).Count() != paragraphs.Length)
            throw Invalid("The title, subtitle or paragraphs did not pass validation.");

        if (source is null && Words.Matches(string.Join(" ", paragraphs)).Count < 500)
            throw Invalid("The English article has fewer than 500 words.");
        if (source is not null && (source.Structure != structure || source.Body == body))
            throw Invalid("The translation must preserve the English structure and translate the body.");

        return new PromptCronText(title, subtitle, body, structure);
    }

    internal static string HtmlSource(PromptCronText article) =>
        $"<h1>{WebUtility.HtmlEncode(article.Title)}</h1>\n<p>{WebUtility.HtmlEncode(article.Subtitle)}</p>\n{article.Body}";

    internal static PromptCronMetadata Metadata(string text)
    {
        var value = text.Trim();
        if (value.StartsWith("```json", StringComparison.OrdinalIgnoreCase) && value.EndsWith("```", StringComparison.Ordinal))
            value = value[7..^3].Trim();

        var data = JsonSerializer.Deserialize<PromptCronMetadata>(value, Json);
        if (data is null || string.IsNullOrWhiteSpace(data.Slug) || !Regex.IsMatch(data.Slug, "^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.NonBacktracking)
            || data.Slug.Length > PromptCronSlug.MaxLength
            || !IsValidSeo(data.SeoTitle, data.SeoDescription)
            || !IsValidSeo(data.SeoTitleTr, data.SeoDescriptionTr)
            || !IsValidSeo(data.SeoTitlePt, data.SeoDescriptionPt)
            || AllEqual(data.SeoTitle, data.SeoTitleTr, data.SeoTitlePt)
            || AllEqual(data.SeoDescription, data.SeoDescriptionTr, data.SeoDescriptionPt)
            || string.IsNullOrWhiteSpace(data.ImagePrompt) || data.ImagePrompt.Length > 2_000
            || !data.ImagePrompt.Contains("no text", StringComparison.OrdinalIgnoreCase)
            || !data.ImagePrompt.Contains("no logos", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(data.ImageAltText) || data.ImageAltText.Length > 300)
            throw Invalid("The article metadata or cover prompt did not pass validation.");

        return data;
    }

    private static bool IsValidSeo(string? title, string? description) =>
        !string.IsNullOrWhiteSpace(title) && title.Length <= 300
        && !string.IsNullOrWhiteSpace(description) && description.Length is >= 140 and <= 160;

    // Three languages must not ship identical wording; that signals untranslated copy.
    private static bool AllEqual(string? en, string? tr, string? pt) =>
        string.Equals(en, tr, StringComparison.OrdinalIgnoreCase) && string.Equals(en, pt, StringComparison.OrdinalIgnoreCase);

    internal static bool IsTooSimilar(string body, string previous)
    {
        var current = Ngrams(body);
        var existing = Ngrams(previous);
        if (current.Count == 0 || existing.Count == 0) return false;
        var shared = current.Count(existing.Contains);
        return (double)shared / (current.Count + existing.Count - shared) >= 0.28;
    }

    private static HashSet<string> Ngrams(string html)
    {
        var plain = WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]*>", " ", RegexOptions.NonBacktracking)).ToLowerInvariant();
        var words = Words.Matches(plain).Select(match => match.Value).ToArray();
        var groups = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index <= words.Length - 8; index++)
            groups.Add(string.Join(' ', words, index, 8));
        return groups;
    }

    private static PromptCronProviderException Invalid(string message) => new(message, true);
}
