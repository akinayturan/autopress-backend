using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using AutoPress.Models.Websites;
using AutoPress.Services;
using AutoPress.Services.WordPressWxr;
using AutoPress.Storage;
using Microsoft.EntityFrameworkCore;

// Local, offline site registration + WordPress WXR import command.
//
// Usage:
//   autopress-importer register-site --site <key> --name <name> --domain <domain>
//       [--language tr] [--default] [--database <connstr>] [--report <file>]
//   autopress-importer import --xml <file> --site <key> [--dry-run]
//       [--database <connstr>] [--uploads-dir <dir>] [--media-target <dir>]
//       [--media-request-path /uploads] [--report <file>]
//
// The database connection string comes from --database, the 'database'
// environment variable (same convention as the API), or the Database
// environment variable. Nothing is fetched from the network and no publishing
// jobs are triggered.

var command = args.Length > 0 ? args[0].ToLowerInvariant() : null;
var options = ParseOptions(args[1..]);

if (command is null || options.TryGetValue("help", out _) || command is "-h" or "--help")
{
    PrintUsage();
    return options.Count == 0 && command is null ? 2 : 0;
}

var connectionString =
    GetRequired(options, "database")
    ?? Environment.GetEnvironmentVariable("database")
    ?? Environment.GetEnvironmentVariable("DATABASE");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("error: --database (or the 'database' environment variable) is required.");
    return 2;
}

var builder = new DbContextOptionsBuilder<AppDbContext>();
builder.UseNpgsql(connectionString);
await using var db = new AppDbContext(builder.Options);

var reportPath = options.TryGetValue("report", out var reportOption) ? reportOption : null;

switch (command)
{
    case "register-site":
        return await RegisterSiteAsync(db, options, reportPath);
    case "import":
        return await ImportAsync(db, options, reportPath);
    default:
        Console.Error.WriteLine($"error: unknown command '{command}'.");
        PrintUsage();
        return 2;
}

static async Task<int> RegisterSiteAsync(AppDbContext db, Dictionary<string, string?> options, string? reportPath)
{
    var siteKey = GetRequired(options, "site") ?? throw Required("site");
    var name = GetRequired(options, "name") ?? throw Required("name");
    var domain = GetRequired(options, "domain") ?? throw Required("domain");
    var language = GetRequired(options, "language") ?? "tr";

    var websites = new WebsiteService(db);
    var request = new UpsertWebsiteRequest
    {
        Name = name,
        Slug = siteKey,
        Domain = domain,
        DefaultLanguageCode = language,
        IsActive = true,
        IsDefault = options.ContainsKey("default")
    };

    var website = await websites.EnsureAsync(request);
    Console.WriteLine(
        $"registered site '{website.Slug}' (id={website.Id}, domain={website.Domain}, language={website.DefaultLanguageCode}, default={website.IsDefault})");

    if (reportPath is not null)
    {
        await File.WriteAllTextAsync(reportPath, JsonSerializer.Serialize(
            new
            {
                command = "register-site",
                generatedAt = DateTimeOffset.UtcNow,
                siteKey = website.Slug,
                websiteId = website.Id,
                domain = website.Domain,
                defaultLanguageCode = website.DefaultLanguageCode,
                isDefault = website.IsDefault
            }, ProgramJson.Options));
    }

    return 0;
}

static async Task<int> ImportAsync(AppDbContext db, Dictionary<string, string?> options, string? reportPath)
{
    var xmlPath = GetRequired(options, "xml") ?? throw Required("xml");
    var siteKey = GetRequired(options, "site") ?? throw Required("site");
    var dryRun = options.ContainsKey("dry-run");
    var uploadsDir = GetRequired(options, "uploads-dir");
    var mediaTarget = GetRequired(options, "media-target");
    var mediaRequestPath = GetRequired(options, "media-request-path") ?? "/uploads";

    if (!File.Exists(xmlPath))
    {
        Console.Error.WriteLine($"error: XML file not found: {xmlPath}");
        return 2;
    }

    if (uploadsDir is not null && mediaTarget is null)
    {
        Console.Error.WriteLine("error: --media-target is required when --uploads-dir is provided.");
        return 2;
    }

    var importer = new WordPressWxrImportService(db);
    var report = await importer.RunAsync(new WordPressWxrImportOptions
    {
        XmlPath = xmlPath,
        SiteKey = siteKey,
        DryRun = dryRun,
        PreviewNewSite = options.ContainsKey("preview-new-site"),
        UploadsSourceDir = uploadsDir,
        MediaTargetDir = mediaTarget,
        MediaRequestPath = mediaRequestPath
    });

    PrintSummary(report);

    reportPath ??= Path.Combine(
        Directory.GetCurrentDirectory(),
        $"wxr-import-{siteKey}{(dryRun ? "-dry-run" : "")}.json");
    await File.WriteAllTextAsync(reportPath, JsonSerializer.Serialize(report, ProgramJson.Options));
    Console.WriteLine($"report written to {reportPath}");
    return 0;
}

static void PrintSummary(WordPressWxrImportReport report)
{
    Console.WriteLine($"site={report.SiteKey} (id={report.WebsiteId}) dryRun={report.DryRun}");
    Console.WriteLine("source counts:");
    foreach (var (key, count) in report.SourceCounts)
    {
        Console.WriteLine($"  {key}: {count}");
    }

    if (report.SkippedTypes.Count > 0)
    {
        Console.WriteLine("skipped types: " +
            string.Join(", ", report.SkippedTypes.Select(entry => $"{entry.Key}={entry.Value}")));
    }

    Console.WriteLine("status mappings:");
    foreach (var mapping in report.StatusMappings)
    {
        Console.WriteLine($"  {mapping.SourceStatus} -> {mapping.TargetStatus}: {mapping.Count}");
    }

    var counts = report.DryRun ? report.Planned : report.Written;
    Console.WriteLine(
        $"planned/written: posts +{counts.PostsCreated}/~{counts.PostsUpdated}, " +
        $"pages +{counts.PagesCreated}/~{counts.PagesUpdated}, " +
        $"categories +{counts.CategoriesCreated}/~{counts.CategoriesUpdated}, " +
        $"tags +{counts.TagsCreated}/~{counts.TagsUpdated}, " +
        $"media +{counts.MediaCreated}/~{counts.MediaUpdated}, " +
        $"seo +{counts.SeoCreated}/~{counts.SeoUpdated}");
    Console.WriteLine(
        $"media: attachments={report.Media.AttachmentRecords}, local={report.Media.FilesFoundLocally}, " +
        $"missing={report.Media.FilesMissingLocally}, brokenFeatured={report.Media.BrokenFeaturedReferences}, " +
        $"legacyHosting={report.Media.LegacyHostingDependency}");
    Console.WriteLine(
        $"content uploads: referenced={report.Media.ContentUploadPathsReferenced}, " +
        $"unresolved={report.Media.ContentUploadPathsUnresolved}, " +
        $"legacyHosted={report.Media.ContentUploadPathsLegacyHosted}");
    Console.WriteLine($"seo: titles={report.Seo.TitlesMapped}, descriptions={report.Seo.DescriptionsMapped}, " +
        $"robots={report.Seo.RobotsMapped}, ogImages={report.Seo.OgImagesMapped}");
    Console.WriteLine(
        $"comments: source={report.Comments.SourceByStatus.Values.Sum()}, " +
        $"imported +{report.Comments.ImportedCreated}/~{report.Comments.ImportedUpdated}, " +
        $"public={report.Comments.PubliclyVisible}, unsupportedParent={report.Comments.NotImportedUnsupportedParent}, " +
        $"pingbackTrackback={report.Comments.PingbacksTrackbacksStored}, orphanedReplies={report.Comments.OrphanedReplies.Count}, " +
        $"missingAuthorNames={report.Comments.MissingAuthorNames}");
    Console.WriteLine($"url conflicts: {report.UrlConflicts.Count}, redirects: {report.Redirects.Count}, " +
        $"non-public stored: {report.NonPublicItems.Count}");
    foreach (var conflict in report.UrlConflicts.Take(10))
    {
        Console.WriteLine($"  {conflict.PostType} {conflict.WordPressId}: {conflict.OriginalPath} -> {conflict.FinalPath} ({conflict.OwnerOfOriginal})");
    }

    foreach (var redirect in report.Redirects.Take(10))
    {
        Console.WriteLine($"  redirect {redirect.From} -> {redirect.To} ({redirect.Reason})");
    }

    foreach (var warning in report.Warnings.Take(20))
    {
        Console.WriteLine($"  warning: {warning}");
    }

    if (report.Warnings.Count > 20)
    {
        Console.WriteLine($"  ... {report.Warnings.Count - 20} more warnings (see report)");
    }
}

static Dictionary<string, string?> ParseOptions(string[] args)
{
    var options = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
    for (var i = 0; i < args.Length; i++)
    {
        var arg = args[i];
        if (!arg.StartsWith("--", StringComparison.Ordinal))
        {
            continue;
        }

        var key = arg[2..];
        string? value = null;
        var equals = key.IndexOf('=');
        if (equals >= 0)
        {
            value = key[(equals + 1)..];
            key = key[..equals];
        }
        else if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
        {
            value = args[++i];
        }

        options[key] = value;
    }

    return options;
}

static string? GetRequired(Dictionary<string, string?> options, string key)
    => options.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;

static InvalidOperationException Required(string key)
    => new($"--{key} is required.");

static void PrintUsage()
{
    Console.WriteLine("""
        AutoPress local site registration and offline WordPress WXR import.

        Commands:
          register-site --site <key> --name <name> --domain <domain> [--language tr] [--default]
                        [--database <connstr>] [--report <file>]
            Registers a website by its stable site key. Repeatable: re-running with the
            same inputs updates the site instead of creating a duplicate.

          import --xml <file> --site <key> [--dry-run [--preview-new-site]] [--database <connstr>]
                 [--uploads-dir <dir>] [--media-target <dir> --media-request-path /uploads]
                 [--report <file>]
            Imports posts/pages/attachments from a local WordPress WXR export into the
            site registered under <key>. --dry-run validates and reports without writing.

        Connection string: --database <connstr> or the 'database' environment variable
        (same convention as the API). Examples:
          database='Host=localhost;Port=5432;Database=autopress;Username=autopress;Password=...'
        """);
}

internal static class ProgramJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };
}
