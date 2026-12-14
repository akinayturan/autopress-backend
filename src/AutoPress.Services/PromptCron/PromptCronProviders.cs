using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace AutoPress.Services.PromptCron;

public interface IPromptCronProviders
{
    Task<string> WriteAsync(string instruction, string input, int maxTokens, CancellationToken token);
    Task<PromptCronCover> GenerateCoverAsync(string prompt, CancellationToken token);
    Task<bool> IsPublicAsync(string url, CancellationToken token);
}

public sealed record PromptCronCover(byte[] Bytes, string ContentType);

public sealed class PromptCronProviderException(string message, bool retryable, TimeSpan? retryAfter = null) : Exception(message)
{
    public bool Retryable { get; } = retryable;
    public TimeSpan? RetryAfter { get; } = retryAfter;
}

public sealed class PromptCronProviders(HttpClient http, IOptions<PromptCronOptions> options) : IPromptCronProviders
{
    private const string Evren = "https://evren-llmapi.ssyz.org.tr/v1/chat/completions";
    private const string Model = "qwen3.8-flash-next";
    private const string CoverModel = "@cf/black-forest-labs/flux-2-klein-4b";
    private const int MaxCoverBytes = 8 * 1024 * 1024;

    public async Task<string> WriteAsync(string instruction, string input, int maxTokens, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        var ct = timeout.Token;
        using var request = new HttpRequestMessage(HttpMethod.Post, Evren);
        request.Headers.Add("X-API-Key", options.Value.EvrenApiKey);
        request.Content = JsonContent.Create(new
        {
            model = Model,
            stream = true,
            reasoning_effort = "low",
            max_tokens = maxTokens,
            messages = new[]
            {
                new { role = "system", content = instruction },
                new { role = "user", content = input }
            }
        });

        try
        {
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            await EnsureSuccessAsync(response, "Evren", ct);
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            var output = new StringBuilder();
            while (await reader.ReadLineAsync(ct) is { } line)
            {
                if (!line.StartsWith("data:", StringComparison.Ordinal)) continue;
                var value = line[5..].Trim();
                if (value == "[DONE]") break;
                if (value.Length == 0) continue;

                using var chunk = JsonDocument.Parse(value);
                if (chunk.RootElement.TryGetProperty("error", out _))
                    throw new PromptCronProviderException("Evren interrupted the response stream.", true);
                if (!chunk.RootElement.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
                    continue;

                var choice = choices[0];
                if (choice.TryGetProperty("delta", out var delta) && delta.TryGetProperty("content", out var content)
                    && content.ValueKind == JsonValueKind.String)
                    output.Append(content.GetString());

                if (output.Length > 40_000)
                    throw new PromptCronProviderException("Evren exceeded the expected output size.", true);
                if (choice.TryGetProperty("finish_reason", out var finish) && finish.ValueKind == JsonValueKind.String)
                {
                    var finishReason = finish.GetString();
                    if (finishReason == "stop" && output.Length > 0) return output.ToString().Trim();
                    throw new PromptCronProviderException($"Evren did not complete the text output ({finishReason ?? "unknown"}).", true);
                }
            }

            throw new PromptCronProviderException("Evren ended the stream before completing the text.", true);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            throw new PromptCronProviderException("Evren timed out.", true);
        }
    }

    public async Task<PromptCronCover> GenerateCoverAsync(string prompt, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(75));
        var ct = timeout.Token;
        var account = Uri.EscapeDataString(options.Value.CloudflareAccountId);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://api.cloudflare.com/client/v4/accounts/{account}/ai/run/{CoverModel}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.CloudflareApiToken);
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(prompt), "prompt");
        form.Add(new StringContent("1024"), "width");
        form.Add(new StringContent("768"), "height");
        request.Content = form;

        try
        {
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            await EnsureSuccessAsync(response, "Cloudflare", ct);
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var buffer = new MemoryStream();
            var chunk = new byte[8192];
            int size;
            while ((size = await stream.ReadAsync(chunk, ct)) != 0)
            {
                if (buffer.Length + size > MaxCoverBytes * 2)
                    throw new PromptCronProviderException("Cloudflare returned an oversized cover.", false);
                buffer.Write(chunk, 0, size);
            }

            var bytes = buffer.ToArray();
            if (response.Content.Headers.ContentType?.MediaType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) != true)
            {
                using var body = JsonDocument.Parse(bytes);
                var root = body.RootElement;
                var result = root.TryGetProperty("result", out var wrapped) ? wrapped : root;
                if (!result.TryGetProperty("image", out var image) || image.ValueKind != JsonValueKind.String)
                    throw new PromptCronProviderException("Cloudflare returned no cover.", true);
                bytes = image.GetBytesFromBase64();
            }

            return bytes.Length is >= 1024 and <= MaxCoverBytes
                ? new PromptCronCover(bytes, ImageType(bytes))
                : throw new PromptCronProviderException("Cloudflare returned an invalid cover size.", true);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            throw new PromptCronProviderException("Cloudflare timed out.", true);
        }
    }

    public async Task<bool> IsPublicAsync(string url, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(12));
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        if (response.StatusCode != HttpStatusCode.OK || response.Content.Headers.ContentType?.MediaType != "text/html")
            return false;

        var html = await response.Content.ReadAsStringAsync(timeout.Token);
        var article = html.IndexOf("\"@type\":\"BlogPosting\"", StringComparison.Ordinal);
        if (article < 0) return false;
        var scriptEnd = html.IndexOf("</script>", article, StringComparison.Ordinal);
        return scriptEnd > article && html.AsSpan(article, scriptEnd - article)
            .Contains($"\"url\":{JsonSerializer.Serialize(url)}", StringComparison.Ordinal);
    }

    internal static string ImageType(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith(new byte[] { 0xff, 0xd8, 0xff })) return "image/jpeg";
        if (bytes.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a })) return "image/png";
        if (bytes.Length >= 12 && bytes.StartsWith("RIFF"u8) && bytes[8..].StartsWith("WEBP"u8)) return "image/webp";
        throw new PromptCronProviderException("Cloudflare returned an unsupported image format.", true);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, string provider, CancellationToken token)
    {
        if (response.IsSuccessStatusCode) return;
        var retryable = response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.RequestTimeout || (int)response.StatusCode >= 500;
        var retryAfter = response.Headers.RetryAfter;
        var delay = retryAfter?.Delta ?? (retryAfter?.Date - DateTimeOffset.UtcNow);
        string? code = null;
        try
        {
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
            if (body.RootElement.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object
                && error.TryGetProperty("code", out var field) && field.ValueKind == JsonValueKind.String)
            {
                var value = field.GetString()!;
                if (value.Length <= 80 && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-'))
                    code = value;
            }
        }
        catch (JsonException)
        {
            // Some gateway errors have no JSON body.
        }

        throw new PromptCronProviderException(
            $"{provider} returned HTTP {(int)response.StatusCode}{(code is null ? "." : $" ({code}).")}", retryable, delay);
    }
}
