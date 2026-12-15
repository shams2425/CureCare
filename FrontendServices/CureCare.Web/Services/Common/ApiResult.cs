using System.Net;

namespace CureCare.Web.Services.Common;

/// <summary>
/// Standardized result returned by CureCare API client services.
/// Keeps HTTP/JSON transport details isolated from MVC controllers and views.
/// </summary>
public class ApiResult
{
    public bool Succeeded { get; init; }
    public HttpStatusCode? StatusCode { get; init; }
    public string? ErrorMessage { get; init; }
    public Dictionary<string, string[]> ValidationErrors { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public bool IsServiceUnavailable { get; init; }
    public bool IsIntegrationPending { get; init; }

    public static ApiResult Success(HttpStatusCode statusCode = HttpStatusCode.OK) => new()
    {
        Succeeded = true,
        StatusCode = statusCode
    };

    public static ApiResult Failure(
        string errorMessage,
        HttpStatusCode? statusCode = null,
        Dictionary<string, string[]>? validationErrors = null,
        bool isServiceUnavailable = false,
        bool isIntegrationPending = false) => new()
    {
        Succeeded = false,
        ErrorMessage = errorMessage,
        StatusCode = statusCode,
        ValidationErrors = validationErrors ?? new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase),
        IsServiceUnavailable = isServiceUnavailable,
        IsIntegrationPending = isIntegrationPending
    };
}

public class ApiResult<T> : ApiResult
{
    public T? Data { get; init; }

    public static ApiResult<T> Success(T data, HttpStatusCode statusCode = HttpStatusCode.OK) => new()
    {
        Succeeded = true,
        Data = data,
        StatusCode = statusCode
    };

    public new static ApiResult<T> Failure(
        string errorMessage,
        HttpStatusCode? statusCode = null,
        Dictionary<string, string[]>? validationErrors = null,
        bool isServiceUnavailable = false,
        bool isIntegrationPending = false) => new()
    {
        Succeeded = false,
        ErrorMessage = errorMessage,
        StatusCode = statusCode,
        ValidationErrors = validationErrors ?? new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase),
        IsServiceUnavailable = isServiceUnavailable,
        IsIntegrationPending = isIntegrationPending
    };
}
