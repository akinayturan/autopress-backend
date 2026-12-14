using System.Net;
using System.Text.Json;

namespace EskipanoPromptGenerator;

internal sealed class CloudflareImageGeneratorClient
{
    internal const string Model = "@cf/black-forest-labs/flux-2-klein-4b";
    private const int MaxRetryAttempts = 3;
    private const int BaseDelayMilliseconds = 1500;

    public async Task<GeneratedImage> GenerateImageAsync(HttpClient httpClient, CancellationToken cancellationToken, string prompt, string apiToken, string accountId, int width, int height)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new ArgumentException("Image prompt cannot be empty.", nameof(prompt));
        }

        if (string.IsNullOrWhiteSpace(apiToken))
        {
            throw new ArgumentException("Cloudflare API token cannot be empty.", nameof(apiToken));
        }

        if (string.IsNullOrWhiteSpace(accountId))
        {
            throw new ArgumentException("Cloudflare account ID cannot be empty.", nameof(accountId));
        }

        var endpoint = $"https://api.cloudflare.com/client/v4/accounts/{accountId}/ai/run/{Model}";

        for (var attempt = 0; attempt < MaxRetryAttempts; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiToken);
            var form = new MultipartFormDataContent();
            form.Add(new StringContent(prompt), "prompt");
            form.Add(new StringContent(width.ToString(System.Globalization.CultureInfo.InvariantCulture)), "width");
            form.Add(new StringContent(height.ToString(System.Globalization.CultureInfo.InvariantCulture)), "height");
            request.Content = form;

            using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                if (response.Content.Headers.ContentType?.MediaType?.StartsWith("image/") == true)
                {
                    var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
                    return CreateImage(bytes);
                }

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
                var result = json.RootElement.TryGetProperty("result", out var wrapped) ? wrapped : json.RootElement;
                if (result.ValueKind != JsonValueKind.Object || !result.TryGetProperty("image", out var image) ||
                    image.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(image.GetString()))
                {
                    throw new InvalidOperationException("Cloudflare Workers AI response did not include image data.");
                }

                return CreateImage(image.GetBytesFromBase64());
            }

            var isTransient = response.StatusCode == HttpStatusCode.TooManyRequests ||
                              response.StatusCode == HttpStatusCode.InternalServerError ||
                              response.StatusCode == HttpStatusCode.BadGateway ||
                              response.StatusCode == HttpStatusCode.ServiceUnavailable ||
                              response.StatusCode == HttpStatusCode.GatewayTimeout;

            if (!isTransient || attempt == MaxRetryAttempts - 1)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                throw new InvalidOperationException($"Cloudflare Workers AI image API error for model '{Model}': {(int)response.StatusCode} {response.StatusCode} - {errorBody}");
            }

            var delay = GetRetryDelay(response.Headers.RetryAfter, attempt);
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }

        throw new InvalidOperationException("Cloudflare Workers AI image API could not be reached after retries.");
    }

    private static GeneratedImage CreateImage(byte[] bytes)
    {
        ReadOnlySpan<byte> signature = bytes;
        if (signature.StartsWith(new byte[] { 0xff, 0xd8, 0xff }))
        {
            return new GeneratedImage(bytes, ".jpg");
        }

        if (signature.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }))
        {
            return new GeneratedImage(bytes, ".png");
        }

        if (signature.Length >= 12 && signature.StartsWith("RIFF"u8) && signature[8..].StartsWith("WEBP"u8))
        {
            return new GeneratedImage(bytes, ".webp");
        }

        throw new InvalidOperationException("Cloudflare returned an unsupported image format.");
    }

    private static TimeSpan GetRetryDelay(System.Net.Http.Headers.RetryConditionHeaderValue? retryAfter, int attempt)
    {
        if (retryAfter?.Delta is { } delta)
        {
            return delta < TimeSpan.FromMilliseconds(BaseDelayMilliseconds)
                ? TimeSpan.FromMilliseconds(BaseDelayMilliseconds)
                : delta;
        }

        return TimeSpan.FromMilliseconds(BaseDelayMilliseconds * (1 << attempt));
    }
}

internal readonly record struct GeneratedImage(byte[] Bytes, string FileExtension);
