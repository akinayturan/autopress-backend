using System.Net;
using System.Text;
using System.Text.Json;

namespace EskipanoPromptGenerator;

internal sealed class AIHordeImageGeneratorClient
{
    private const string DefaultApiBase = "https://aihorde.net/api/v2";
    private const string DefaultAnonymousApiKey = "0000000000";
    private const int PollIntervalMilliseconds = 5000;
    private const int MaxPollAttempts = 60;
    private const string ClientAgent = "autopress:1.0:https://eskipano.com";
    private const int AnonymousMaxDimension = 512;
    private const int DefaultStepCount = 30;
    private const int AnonymousStepCount = 12;

    public async Task<GeneratedImageResult> GenerateImageAsync(HttpClient httpClient, CancellationToken cancellationToken, string prompt, string? apiKey, string? modelName = null, ImageAspectRatioOptions? aspectRatio = null)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new ArgumentException("Image prompt cannot be empty.", nameof(prompt));
        }

        var effectiveApiKey = string.IsNullOrWhiteSpace(apiKey) ? DefaultAnonymousApiKey : apiKey.Trim();
        var requestId = await SubmitGenerationAsync(httpClient, cancellationToken, prompt, effectiveApiKey, modelName, aspectRatio).ConfigureAwait(false);
        return await PollAndFetchResultAsync(httpClient, cancellationToken, requestId, effectiveApiKey).ConfigureAwait(false);
    }

    private static async Task<string> SubmitGenerationAsync(HttpClient httpClient, CancellationToken cancellationToken, string prompt, string apiKey, string? modelName, ImageAspectRatioOptions? aspectRatio)
    {
        var (width, height) = ResolveDimensions(aspectRatio, apiKey);
        var steps = string.Equals(apiKey, DefaultAnonymousApiKey, StringComparison.Ordinal)
            ? AnonymousStepCount
            : DefaultStepCount;

        var payload = new Dictionary<string, object?>
        {
            ["prompt"] = prompt,
            ["params"] = new Dictionary<string, object?>
            {
                ["width"] = width,
                ["height"] = height,
                ["steps"] = steps,
                ["cfg_scale"] = 7.5,
                ["sampler_name"] = "k_euler_a",
                ["n"] = 1
            },
            ["nsfw"] = false,
            ["censor_nsfw"] = true,
            ["trusted_workers"] = false
        };

        if (!string.IsNullOrWhiteSpace(modelName))
        {
            payload["models"] = new[] { modelName.Trim() };
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{DefaultApiBase}/generate/async");
        request.Headers.Add("apikey", apiKey);
        request.Headers.Add("Client-Agent", ClientAgent);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            var isKudosUpfront = response.StatusCode == HttpStatusCode.Forbidden &&
                                 responseBody.Contains("\"rc\":\"KudosUpfront\"", StringComparison.OrdinalIgnoreCase);
            var isRateLimited = response.StatusCode == HttpStatusCode.TooManyRequests;

            if (isKudosUpfront || isRateLimited)
            {
                throw new AIHordeImageApiException(
                    response.StatusCode,
                    responseBody,
                    $"AI Horde image API submit error: {(int)response.StatusCode} {response.StatusCode} - {responseBody}",
                    isKudosUpfront,
                    isRateLimited);
            }

            throw new InvalidOperationException($"AI Horde image API submit error: {(int)response.StatusCode} {response.StatusCode} - {responseBody}");
        }

        using var json = JsonDocument.Parse(responseBody);
        if (!json.RootElement.TryGetProperty("id", out var idElement) || string.IsNullOrWhiteSpace(idElement.GetString()))
        {
            throw new InvalidOperationException($"AI Horde image API submit response did not include an id. Response: {responseBody}");
        }

        return idElement.GetString()!;
    }

    private static async Task<GeneratedImageResult> PollAndFetchResultAsync(HttpClient httpClient, CancellationToken cancellationToken, string requestId, string apiKey)
    {
        for (var attempt = 0; attempt < MaxPollAttempts; attempt++)
        {
            var checkResponse = await GetJsonAsync(httpClient, cancellationToken, $"{DefaultApiBase}/generate/check/{requestId}", apiKey).ConfigureAwait(false);
            using var checkJson = JsonDocument.Parse(checkResponse);
            var root = checkJson.RootElement;

            if (root.TryGetProperty("faulted", out var faultedElement) && faultedElement.ValueKind == JsonValueKind.True)
            {
                throw new InvalidOperationException($"AI Horde generation faulted for request '{requestId}'. Response: {checkResponse}");
            }

            if (root.TryGetProperty("done", out var doneElement) && doneElement.ValueKind == JsonValueKind.True)
            {
                var statusResponse = await GetJsonAsync(httpClient, cancellationToken, $"{DefaultApiBase}/generate/status/{requestId}", apiKey).ConfigureAwait(false);
                return await ExtractGeneratedImageAsync(httpClient, cancellationToken, statusResponse).ConfigureAwait(false);
            }

            await Task.Delay(PollIntervalMilliseconds, cancellationToken).ConfigureAwait(false);
        }

        throw new InvalidOperationException($"AI Horde image generation timed out while waiting for request '{requestId}'.");
    }

    private static async Task<string> GetJsonAsync(HttpClient httpClient, CancellationToken cancellationToken, string endpoint, string apiKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        request.Headers.Add("apikey", apiKey);
        request.Headers.Add("Client-Agent", ClientAgent);

        using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"AI Horde image API status error: {(int)response.StatusCode} {response.StatusCode} - {responseBody}");
        }

        return responseBody;
    }

    private static async Task<GeneratedImageResult> ExtractGeneratedImageAsync(HttpClient httpClient, CancellationToken cancellationToken, string responseBody)
    {
        using var json = JsonDocument.Parse(responseBody);
        if (!json.RootElement.TryGetProperty("generations", out var generationsElement) || generationsElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException($"AI Horde status response did not include generations. Response: {responseBody}");
        }

        foreach (var generation in generationsElement.EnumerateArray())
        {
            if (!generation.TryGetProperty("img", out var imageElement))
            {
                continue;
            }

            var imageValue = imageElement.GetString();
            if (string.IsNullOrWhiteSpace(imageValue))
            {
                continue;
            }

            if (Uri.TryCreate(imageValue, UriKind.Absolute, out var imageUri))
            {
                using var imageResponse = await httpClient.GetAsync(imageUri, cancellationToken).ConfigureAwait(false);
                var imageBytes = await imageResponse.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
                if (!imageResponse.IsSuccessStatusCode)
                {
                    var errorBody = Encoding.UTF8.GetString(imageBytes);
                    throw new InvalidOperationException($"AI Horde image download error: {(int)imageResponse.StatusCode} {imageResponse.StatusCode} - {errorBody}");
                }

                var mimeType = imageResponse.Content.Headers.ContentType?.MediaType ?? "image/png";
                return new GeneratedImageResult(imageBytes, mimeType);
            }

            if (TryDecodeBase64Image(imageValue, out var bytes))
            {
                return new GeneratedImageResult(bytes, "image/png");
            }
        }

        throw new InvalidOperationException($"AI Horde status response did not include a usable image. Response: {responseBody}");
    }

    private static bool TryDecodeBase64Image(string value, out byte[] bytes)
    {
        bytes = Array.Empty<byte>();
        try
        {
            var base64 = value;
            var prefixIndex = value.IndexOf("base64,", StringComparison.OrdinalIgnoreCase);
            if (prefixIndex >= 0)
            {
                base64 = value[(prefixIndex + "base64,".Length)..];
            }

            bytes = Convert.FromBase64String(base64);
            return bytes.Length > 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static (int Width, int Height) ResolveDimensions(ImageAspectRatioOptions? aspectRatio, string apiKey)
    {
        var width = aspectRatio?.Width ?? 1024;
        var height = aspectRatio?.Height ?? 1024;

        if (!string.Equals(apiKey, DefaultAnonymousApiKey, StringComparison.Ordinal))
        {
            return (width, height);
        }

        var maxDimension = Math.Max(width, height);
        if (maxDimension <= AnonymousMaxDimension)
        {
            return (width, height);
        }

        var scale = (double)AnonymousMaxDimension / maxDimension;
        var scaledWidth = Math.Max(64, (int)Math.Round(width * scale / 64d) * 64);
        var scaledHeight = Math.Max(64, (int)Math.Round(height * scale / 64d) * 64);
        return (scaledWidth, scaledHeight);
    }
}

internal sealed class AIHordeImageApiException : Exception
{
    public AIHordeImageApiException(HttpStatusCode statusCode, string responseBody, string message, bool isKudosUpfront, bool isRateLimited)
        : base(message)
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
        IsKudosUpfront = isKudosUpfront;
        IsRateLimited = isRateLimited;
    }

    public HttpStatusCode StatusCode { get; }
    public string ResponseBody { get; }
    public bool IsKudosUpfront { get; }
    public bool IsRateLimited { get; }
}
