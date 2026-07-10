using System.Net;
using System.Text;
using System.Text.Json;

namespace EskipanoPromptGenerator;

internal sealed class CloudflareImageGeneratorClient
{
    private const string DefaultImageModelName = "@cf/black-forest-labs/flux-1-schnell";
    private const int MaxRetryAttempts = 3;
    private const int BaseDelayMilliseconds = 1500;

    public async Task<GeneratedImageResult> GenerateImageAsync(HttpClient httpClient, CancellationToken cancellationToken, string prompt, string apiToken, string accountId, string? modelName = null)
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

        var model = string.IsNullOrWhiteSpace(modelName) ? DefaultImageModelName : modelName.Trim();
        var endpoint = $"https://api.cloudflare.com/client/v4/accounts/{accountId}/ai/run/{model}";
        var payload = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["prompt"] = prompt,
            ["steps"] = 4,
            ["seed"] = Random.Shared.Next(1, int.MaxValue)
        });

        for (var attempt = 0; attempt < MaxRetryAttempts; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiToken);
            request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

            using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                using var json = JsonDocument.Parse(responseBody);
                if (!TryExtractImage(json.RootElement, out var generatedImage))
                {
                    throw new InvalidOperationException($"Cloudflare Workers AI response did not include image data. Response: {responseBody}");
                }

                return generatedImage;
            }

            var isTransient = response.StatusCode == HttpStatusCode.TooManyRequests ||
                              response.StatusCode == HttpStatusCode.InternalServerError ||
                              response.StatusCode == HttpStatusCode.BadGateway ||
                              response.StatusCode == HttpStatusCode.ServiceUnavailable ||
                              response.StatusCode == HttpStatusCode.GatewayTimeout;

            if (!isTransient || attempt == MaxRetryAttempts - 1)
            {
                throw new InvalidOperationException($"Cloudflare Workers AI image API error for model '{model}': {(int)response.StatusCode} {response.StatusCode} - {responseBody}");
            }

            var delay = GetRetryDelay(response.Headers.RetryAfter, attempt);
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }

        throw new InvalidOperationException("Cloudflare Workers AI image API could not be reached after retries.");
    }

    private static bool TryExtractImage(JsonElement root, out GeneratedImageResult result)
    {
        result = default;

        if (!root.TryGetProperty("result", out var resultElement) ||
            !resultElement.TryGetProperty("image", out var imageElement))
        {
            return false;
        }

        var base64Data = imageElement.GetString();
        if (string.IsNullOrWhiteSpace(base64Data))
        {
            return false;
        }

        result = new GeneratedImageResult(Convert.FromBase64String(base64Data), "image/jpeg");
        return true;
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
