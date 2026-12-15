using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace CureCare.Web.Services.Common;

/// <summary>
/// Shared HTTP response and error-extraction helpers for typed API clients.
/// </summary>
public static class ApiHttpHelper
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public static async Task<ApiResult<T>> ExecuteJsonAsync<T>(
        Func<Task<HttpResponseMessage>> requestAction,
        string serviceName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await requestAction();

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
                if (data is null)
                {
                    return ApiResult<T>.Failure(
                        $"{serviceName} returned an empty response.",
                        response.StatusCode);
                }

                return ApiResult<T>.Success(data, response.StatusCode);
            }

            var (message, validationErrors) = await ExtractErrorAsync(response, cancellationToken);
            return ApiResult<T>.Failure(message, response.StatusCode, validationErrors);
        }
        catch (HttpRequestException)
        {
            return ApiResult<T>.Failure(
                $"{serviceName} is currently unavailable. Please ensure the service is running and try again.",
                isServiceUnavailable: true);
        }
        catch (TaskCanceledException)
        {
            return ApiResult<T>.Failure(
                $"{serviceName} timed out while processing your request.",
                HttpStatusCode.RequestTimeout,
                isServiceUnavailable: true);
        }
        catch (JsonException)
        {
            return ApiResult<T>.Failure(
                $"{serviceName} returned an unexpected response format.");
        }
    }

    public static async Task<ApiResult> ExecuteAsync(
        Func<Task<HttpResponseMessage>> requestAction,
        string serviceName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await requestAction();

            if (response.IsSuccessStatusCode)
            {
                return ApiResult.Success(response.StatusCode);
            }

            var (message, validationErrors) = await ExtractErrorAsync(response, cancellationToken);
            return ApiResult.Failure(message, response.StatusCode, validationErrors);
        }
        catch (HttpRequestException)
        {
            return ApiResult.Failure(
                $"{serviceName} is currently unavailable. Please ensure the service is running and try again.",
                isServiceUnavailable: true);
        }
        catch (TaskCanceledException)
        {
            return ApiResult.Failure(
                $"{serviceName} timed out while processing your request.",
                HttpStatusCode.RequestTimeout,
                isServiceUnavailable: true);
        }
    }

    public static async Task<(string Message, Dictionary<string, string[]> ValidationErrors)> ExtractErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken = default)
    {
        var validationErrors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(content))
        {
            return ($"Request failed with status code {(int)response.StatusCode}.", validationErrors);
        }

        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;

            if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("errors", out var errorsElement) &&
                    errorsElement.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in errorsElement.EnumerateObject())
                    {
                        if (prop.Value.ValueKind == JsonValueKind.Array)
                        {
                            var messages = prop.Value
                                .EnumerateArray()
                                .Select(item => item.GetString())
                                .Where(s => !string.IsNullOrWhiteSpace(s))
                                .Cast<string>()
                                .ToArray();

                            if (messages.Length > 0)
                            {
                                validationErrors[prop.Name] = messages;
                            }
                        }
                    }
                }

                if ((root.TryGetProperty("message", out var msg) || root.TryGetProperty("Message", out msg)) &&
                    msg.ValueKind == JsonValueKind.String)
                {
                    var text = msg.GetString();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        return (text, validationErrors);
                    }
                }

                if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                {
                    var text = detail.GetString();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        return (text, validationErrors);
                    }
                }

                if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                {
                    var text = title.GetString();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        return (text, validationErrors);
                    }
                }

                if (validationErrors.Count > 0)
                {
                    var firstError = validationErrors.Values.SelectMany(v => v).FirstOrDefault();
                    if (!string.IsNullOrWhiteSpace(firstError))
                    {
                        return (firstError, validationErrors);
                    }
                }
            }
            else if (root.ValueKind == JsonValueKind.String)
            {
                var plain = root.GetString();
                if (!string.IsNullOrWhiteSpace(plain))
                {
                    return (plain, validationErrors);
                }
            }
        }
        catch (JsonException)
        {
            var trimmed = content.Trim().Trim('"');
            if (!string.IsNullOrWhiteSpace(trimmed) && trimmed.Length <= 240)
            {
                return (trimmed, validationErrors);
            }
        }

        return ($"Request failed with status code {(int)response.StatusCode}.", validationErrors);
    }
}
