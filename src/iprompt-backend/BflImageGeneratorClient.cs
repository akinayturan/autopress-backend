using System.Net;
using System.Text;
using System.Text.Json;

namespace EskipanoPromptGenerator;

internal sealed class BflImageGeneratorClient
{
    private const string DefaultImageModelName = "flux-pro-1.1";
    private const string ApiBaseUrl = "https://api.bfl.ai/v1";
    private const int MaxPollAttempts = 60;
    private const int PollIntervalMilliseconds = 2000;

    public async Task<GeneratedImageResult> GenerateImageAsync(HttpClient httpClient, CancellationToken cancellationToken, string prompt, string apiKey, string? modelName = null, ImageAspectRatioOptions? aspectRatio = null)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new ArgumentException("Image prompt cannot be empty.", nameof(prompt));
        }

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new ArgumentException("BFL API key cannot be empty.", nameof(apiKey));
        }

        var model = string.IsNullOrWhiteSpace(modelName) ? DefaultImageModelName : modelName.Trim();
        var pollingUrl = await SubmitGenerationAsync(httpClient, cancellationToken, prompt, apiKey.Trim(), model, aspectRatio).ConfigureAwait(false);
        return await PollAndFetchResultAsync(httpClient, cancellationToken, pollingUrl, apiKey.Trim()).ConfigureAwait(false);
    }

    private static async Task<string> SubmitGenerationAsync(HttpClient httpClient, CancellationToken cancellationToken, string prompt, string apiKey, string modelName, ImageAspectRatioOptions? aspectRatio)
    {
        var payload = new Dictionary<string, object?>
        {
            ["prompt"] = prompt,
            ["seed"] = Random.Shared.Next(1, int.MaxValue),
            ["output_format"] = "jpeg"
        };

        if (aspectRatio != null)
        {
            payload["width"] = aspectRatio.Width;
            payload["height"] = aspectRatio.Height;
        }
        else
        {
            payload["width"] = 1024;
            payload["height"] = 1024;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{ApiBaseUrl}/{modelName}");
        request.Headers.Add("x-key", apiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"BFL image API submit error for model '{modelName}': {(int)response.StatusCode} {response.StatusCode} - {responseBody}");
        }

        using var json = JsonDocument.Parse(responseBody);
        if (!json.RootElement.TryGetProperty("polling_url", out var pollingUrlElement) || string.IsNullOrWhiteSpace(pollingUrlElement.GetString()))
        {
            throw new InvalidOperationException($"BFL image API submit response did not include a polling_url. Response: {responseBody}");
        }

        return pollingUrlElement.GetString()!;
    }

    private static async Task<GeneratedImageResult> PollAndFetchResultAsync(HttpClient httpClient, CancellationToken cancellationToken, string pollingUrl, string apiKey)
    {
        for (var attempt = 0; attempt < MaxPollAttempts; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, pollingUrl);
            request.Headers.Add("x-key", apiKey);

            using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"BFL image API polling error: {(int)response.StatusCode} {response.StatusCode} - {responseBody}");
            }

            using var json = JsonDocument.Parse(responseBody);
            var status = json.RootElement.TryGetProperty("status", out var statusElement)
                ? statusElement.GetString()
                : null;

            if (string.Equals(status, "Ready", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(status, "Succeeded", StringComparison.OrdinalIgnoreCase))
            {
                var resultUrl = ExtractResultUrl(json.RootElement, responseBody);
                return await DownloadImageAsync(httpClient, cancellationToken, resultUrl).ConfigureAwait(false);
            }

            if (string.Equals(status, "Error", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(status, "Failed", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"BFL image generation failed. Response: {responseBody}");
            }

            await Task.Delay(PollIntervalMilliseconds, cancellationToken).ConfigureAwait(false);
        }

        throw new InvalidOperationException("BFL image generation timed out while waiting for the result.");
    }

    private static string ExtractResultUrl(JsonElement root, string responseBody)
    {
        if (root.TryGetProperty("result", out var resultElement))
        {
            if (TryGetUrl(resultElement, "sample", out var sampleUrl))
            {
                return sampleUrl;
            }

            if (TryGetUrl(resultElement, "url", out var url))
            {
                return url;
            }
        }

        if (TryGetUrl(root, "sample", out var rootSampleUrl))
        {
            return rootSampleUrl;
        }

        throw new InvalidOperationException($"BFL image API polling response did not include a downloadable image URL. Response: {responseBody}");
    }

    private static bool TryGetUrl(JsonElement parent, string propertyName, out string url)
    {
        url = string.Empty;
        if (!parent.TryGetProperty(propertyName, out var propertyElement))
        {
            return false;
        }

        var value = propertyElement.GetString();
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        url = value;
        return true;
    }

    private static async Task<GeneratedImageResult> DownloadImageAsync(HttpClient httpClient, CancellationToken cancellationToken, string imageUrl)
    {
        using var response = await httpClient.GetAsync(imageUrl, cancellationToken).ConfigureAwait(false);
        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = Encoding.UTF8.GetString(bytes);
            throw new InvalidOperationException($"BFL image download error: {(int)response.StatusCode} {response.StatusCode} - {errorBody}");
        }

        var mimeType = response.Content.Headers.ContentType?.MediaType ?? GuessMimeType(imageUrl);
        return new GeneratedImageResult(bytes, mimeType);
    }

    private static string GuessMimeType(string imageUrl)
    {
        var extension = Path.GetExtension(new Uri(imageUrl).AbsolutePath).ToLowerInvariant();
        return extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            _ => "image/png"
        };
    }
}
