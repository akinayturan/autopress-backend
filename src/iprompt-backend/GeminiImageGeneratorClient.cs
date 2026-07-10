using System.Net;
using System.Text;
using System.Text.Json;

namespace EskipanoPromptGenerator;

internal sealed class GeminiImageGeneratorClient
{
    private const string DefaultImageModelName = "gemini-2.5-flash-image";
    private const int MaxRetryAttempts = 3;
    private const int BaseDelayMilliseconds = 1500;

    public async Task<GeneratedImageResult> GenerateImageAsync(HttpClient httpClient, CancellationToken cancellationToken, string prompt, string apiKey, string? modelName = null, ImageAspectRatioOptions? aspectRatio = null)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new ArgumentException("Image prompt cannot be empty.", nameof(prompt));
        }

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new ArgumentException("API key cannot be empty.", nameof(apiKey));
        }

        var model = string.IsNullOrWhiteSpace(modelName) ? DefaultImageModelName : modelName.Trim();
        var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent";
        var generationConfig = new Dictionary<string, object?>
        {
            ["responseModalities"] = new[] { "IMAGE" }
        };

        if (!string.IsNullOrWhiteSpace(aspectRatio?.GeminiAspectRatio))
        {
            generationConfig["aspectRatio"] = aspectRatio.GeminiAspectRatio;
        }

        var payload = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["contents"] = new[]
            {
                new Dictionary<string, object?>
                {
                    ["parts"] = new[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["text"] = prompt
                        }
                    }
                }
            },
            ["generationConfig"] = generationConfig
        });

        for (var attempt = 0; attempt < MaxRetryAttempts; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Add("X-goog-api-key", apiKey);
            request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

            using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                using var json = JsonDocument.Parse(responseBody);
                if (!TryExtractInlineImage(json.RootElement, out var generatedImage))
                {
                    throw new InvalidOperationException($"Image API response did not include inline image data. Response: {responseBody}");
                }

                return generatedImage;
            }

            var isTransient = response.StatusCode == HttpStatusCode.TooManyRequests ||
                              response.StatusCode == HttpStatusCode.InternalServerError ||
                              response.StatusCode == HttpStatusCode.BadGateway ||
                              response.StatusCode == HttpStatusCode.ServiceUnavailable ||
                              response.StatusCode == HttpStatusCode.GatewayTimeout;
            var isQuotaExhausted = response.StatusCode == HttpStatusCode.TooManyRequests &&
                                   responseBody.Contains("RESOURCE_EXHAUSTED", StringComparison.OrdinalIgnoreCase);
            var isDailyQuotaExhausted = isQuotaExhausted &&
                                        responseBody.Contains("PerDay", StringComparison.OrdinalIgnoreCase);

            if (!isTransient || attempt == MaxRetryAttempts - 1 || isDailyQuotaExhausted)
            {
                throw new GeminiImageApiException(
                    response.StatusCode,
                    responseBody,
                    $"Image API error for model '{model}': {(int)response.StatusCode} {response.StatusCode} - {responseBody}",
                    isQuotaExhausted,
                    isDailyQuotaExhausted,
                    TryGetRetryDelay(responseBody, response.Headers.RetryAfter));
            }

            var delay = TryGetRetryDelay(responseBody, response.Headers.RetryAfter) ?? GetRetryDelayMilliseconds(attempt);
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }

        throw new InvalidOperationException("Image API could not be reached after retries.");
    }

    private static bool TryExtractInlineImage(JsonElement root, out GeneratedImageResult result)
    {
        result = default;

        if (!root.TryGetProperty("candidates", out var candidates) || candidates.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        foreach (var candidate in candidates.EnumerateArray())
        {
            if (!candidate.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var part in parts.EnumerateArray())
            {
                if (!part.TryGetProperty("inlineData", out var inlineData) &&
                    !part.TryGetProperty("inline_data", out inlineData))
                {
                    continue;
                }

                if (!inlineData.TryGetProperty("data", out var dataElement))
                {
                    continue;
                }

                var base64Data = dataElement.GetString();
                if (string.IsNullOrWhiteSpace(base64Data))
                {
                    continue;
                }

                var mimeType = inlineData.TryGetProperty("mimeType", out var mimeTypeElement)
                    ? mimeTypeElement.GetString()
                    : inlineData.TryGetProperty("mime_type", out var alternateMimeTypeElement)
                        ? alternateMimeTypeElement.GetString()
                        : "image/png";

                result = new GeneratedImageResult(
                    Convert.FromBase64String(base64Data),
                    string.IsNullOrWhiteSpace(mimeType) ? "image/png" : mimeType);

                return true;
            }
        }

        return false;
    }

    private static TimeSpan? TryGetRetryDelay(string responseBody, System.Net.Http.Headers.RetryConditionHeaderValue? retryAfter)
    {
        if (retryAfter != null)
        {
            if (retryAfter.Delta.HasValue)
            {
                return retryAfter.Delta.Value < TimeSpan.FromMilliseconds(BaseDelayMilliseconds)
                    ? TimeSpan.FromMilliseconds(BaseDelayMilliseconds)
                    : retryAfter.Delta.Value;
            }

            if (retryAfter.Date.HasValue)
            {
                var wait = retryAfter.Date.Value - DateTimeOffset.UtcNow;
                if (wait > TimeSpan.Zero)
                {
                    return wait < TimeSpan.FromMilliseconds(BaseDelayMilliseconds)
                        ? TimeSpan.FromMilliseconds(BaseDelayMilliseconds)
                        : wait;
                }
            }
        }

        try
        {
            using var json = JsonDocument.Parse(responseBody);
            if (json.RootElement.TryGetProperty("error", out var errorElement) &&
                errorElement.TryGetProperty("details", out var detailsElement) &&
                detailsElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var detail in detailsElement.EnumerateArray())
                {
                    if (!detail.TryGetProperty("@type", out var typeElement) ||
                        !string.Equals(typeElement.GetString(), "type.googleapis.com/google.rpc.RetryInfo", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (!detail.TryGetProperty("retryDelay", out var retryDelayElement))
                    {
                        continue;
                    }

                    if (TryParseRetryDelay(retryDelayElement.GetString(), out var parsedDelay))
                    {
                        return parsedDelay < TimeSpan.FromMilliseconds(BaseDelayMilliseconds)
                            ? TimeSpan.FromMilliseconds(BaseDelayMilliseconds)
                            : parsedDelay;
                    }
                }
            }
        }
        catch (JsonException)
        {
        }

        return null;
    }

    private static bool TryParseRetryDelay(string? value, out TimeSpan delay)
    {
        delay = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var normalized = value.Trim();
        if (normalized.EndsWith("s", StringComparison.OrdinalIgnoreCase) &&
            double.TryParse(normalized[..^1], out var seconds) &&
            seconds >= 0)
        {
            delay = TimeSpan.FromSeconds(seconds);
            return true;
        }

        return TimeSpan.TryParse(normalized, out delay);
    }

    private static TimeSpan GetRetryDelayMilliseconds(int attempt)
    {
        var delayMs = BaseDelayMilliseconds * (1 << attempt);
        return TimeSpan.FromMilliseconds(delayMs);
    }
}

internal readonly record struct GeneratedImageResult(byte[] Bytes, string MimeType)
{
    public string FileExtension =>
        MimeType.ToLowerInvariant() switch
        {
            "image/jpeg" => ".jpg",
            "image/jpg" => ".jpg",
            "image/webp" => ".webp",
            _ => ".png"
        };
}

internal sealed class GeminiImageApiException : Exception
{
    public GeminiImageApiException(HttpStatusCode statusCode, string responseBody, string message, bool isQuotaExhausted, bool isDailyQuotaExhausted, TimeSpan? retryDelay)
        : base(message)
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
        IsQuotaExhausted = isQuotaExhausted;
        IsDailyQuotaExhausted = isDailyQuotaExhausted;
        RetryDelay = retryDelay;
    }

    public HttpStatusCode StatusCode { get; }
    public string ResponseBody { get; }
    public bool IsQuotaExhausted { get; }
    public bool IsDailyQuotaExhausted { get; }
    public TimeSpan? RetryDelay { get; }
}

internal sealed class ImageAspectRatioOptions
{
    public string NormalizedValue { get; init; } = string.Empty;
    public string GeminiAspectRatio { get; init; } = string.Empty;
    public int Width { get; init; }
    public int Height { get; init; }

    public static ImageAspectRatioOptions? Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim() switch
        {
            "1:1" => new ImageAspectRatioOptions { NormalizedValue = "1:1", GeminiAspectRatio = "1:1", Width = 1024, Height = 1024 },
            "16:9" => new ImageAspectRatioOptions { NormalizedValue = "16:9", GeminiAspectRatio = "16:9", Width = 1344, Height = 768 },
            "9:16" => new ImageAspectRatioOptions { NormalizedValue = "9:16", GeminiAspectRatio = "9:16", Width = 768, Height = 1344 },
            "4:3" => new ImageAspectRatioOptions { NormalizedValue = "4:3", GeminiAspectRatio = "4:3", Width = 1152, Height = 864 },
            "3:4" => new ImageAspectRatioOptions { NormalizedValue = "3:4", GeminiAspectRatio = "3:4", Width = 864, Height = 1152 },
            _ => throw new ArgumentException($"Unsupported --aspect-ratio value '{value}'. Supported values: 1:1, 16:9, 9:16, 4:3, 3:4.")
        };
    }
}
