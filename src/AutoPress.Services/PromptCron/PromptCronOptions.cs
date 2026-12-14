namespace AutoPress.Services.PromptCron;

public sealed class PromptCronOptions
{
    public bool Enabled { get; init; }
    public DateOnly StartDate { get; init; } = new(2026, 10, 26);
    public string PublicBaseUrl { get; init; } = "https://eskipano.com";
    public string EvrenApiKey { get; init; } = "";
    public string CloudflareAccountId { get; init; } = "";
    public string CloudflareApiToken { get; init; } = "";

    internal bool Ready => Enabled && !string.IsNullOrWhiteSpace(EvrenApiKey)
        && !string.IsNullOrWhiteSpace(CloudflareAccountId)
        && !string.IsNullOrWhiteSpace(CloudflareApiToken)
        && Uri.TryCreate(PublicBaseUrl, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps && uri.AbsolutePath == "/" && uri.UserInfo.Length == 0
        && uri.Query.Length == 0 && uri.Fragment.Length == 0;
}
