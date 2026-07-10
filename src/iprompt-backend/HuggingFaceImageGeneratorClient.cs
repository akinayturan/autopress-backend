using System.Net;
using System.Text;
using System.Text.Json;

namespace EskipanoPromptGenerator;

internal sealed class HuggingFaceImageGeneratorClient
{
    private const string DefaultImageModelName = "black-forest-labs/FLUX.1-schnell";
    private const int MaxRetryAttempts = 3;
    private const int BaseDelayMilliseconds = 1500;

    public async Task<GeneratedImageResult> GenerateImageAsync(HttpClient httpClient, CancellationToken cancellationToken, string prompt, string accessToken, string? modelName = null, ImageAspectRatioOptions? aspectRatio = null)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new ArgumentException("Image prompt cannot be empty.", nameof(prompt));
        }

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            throw new ArgumentException("Hugging Face access token cannot be empty.", nameof(accessToken));
        }

        var model = string.IsNullOrWhiteSpace(modelName) ? DefaultImageModelName : modelName.Trim();
        var endpoint = $"https://router.huggingface.co/hf-inference/models/{model}";
        var payload = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["inputs"] = prompt,
            ["parameters"] = new Dictionary<string, object?>
            {
                ["num_inference_steps"] = 30,
                ["guidance_scale"] = 7.5,
                ["width"] = aspectRatio?.Width ?? 1024,
                ["height"] = aspectRatio?.Height ?? 1024
            }
        });

        for (var attempt = 0; attempt < MaxRetryAttempts; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            request.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("image/png"));
            request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

            using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
                var mimeType = response.Content.Headers.ContentType?.MediaType ?? "image/png";
                if (bytes.Length == 0)
                {
                    throw new InvalidOperationException($"Hugging Face image API returned an empty response for model '{model}'.");
                }

                return new GeneratedImageResult(bytes, mimeType);
            }

            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            var isTransient = response.StatusCode == HttpStatusCode.TooManyRequests ||
                              response.StatusCode == HttpStatusCode.InternalServerError ||
                              response.StatusCode == HttpStatusCode.BadGateway ||
                              response.StatusCode == HttpStatusCode.ServiceUnavailable ||
                              response.StatusCode == HttpStatusCode.GatewayTimeout;
            var isDeprecatedModel = response.StatusCode == HttpStatusCode.Gone &&
                                    responseBody.Contains("deprecated", StringComparison.OrdinalIgnoreCase);

            if (isDeprecatedModel)
            {
                throw new HuggingFaceImageApiException(
                    response.StatusCode,
                    responseBody,
                    $"Hugging Face image API error for model '{model}': {(int)response.StatusCode} {response.StatusCode} - {responseBody}",
                    isDeprecatedModel: true);
            }

            if (!isTransient || attempt == MaxRetryAttempts - 1)
            {
                throw new InvalidOperationException($"Hugging Face image API error for model '{model}': {(int)response.StatusCode} {response.StatusCode} - {responseBody}");
            }

            var delay = TryGetRetryDelay(responseBody, response.Headers.RetryAfter) ?? TimeSpan.FromMilliseconds(BaseDelayMilliseconds * (1 << attempt));
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }

        throw new InvalidOperationException("Hugging Face image API could not be reached after retries.");
    }

    private static TimeSpan? TryGetRetryDelay(string responseBody, System.Net.Http.Headers.RetryConditionHeaderValue? retryAfter)
    {
        if (retryAfter?.Delta is { } delta)
        {
            return delta < TimeSpan.FromMilliseconds(BaseDelayMilliseconds)
                ? TimeSpan.FromMilliseconds(BaseDelayMilliseconds)
                : delta;
        }

        try
        {
            using var json = JsonDocument.Parse(responseBody);
            if (json.RootElement.TryGetProperty("estimated_time", out var estimatedTimeElement) &&
                estimatedTimeElement.TryGetDouble(out var seconds) &&
                seconds > 0)
            {
                return TimeSpan.FromSeconds(seconds);
            }
        }
        catch (JsonException)
        {
        }

        return null;
    }
}

internal sealed class HuggingFaceImageApiException : Exception
{
    public HuggingFaceImageApiException(HttpStatusCode statusCode, string responseBody, string message, bool isDeprecatedModel)
        : base(message)
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
        IsDeprecatedModel = isDeprecatedModel;
    }

    public HttpStatusCode StatusCode { get; }
    public string ResponseBody { get; }
    public bool IsDeprecatedModel { get; }
}
