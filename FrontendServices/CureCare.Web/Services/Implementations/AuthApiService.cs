using System.Net.Http.Json;
using CureCare.Web.Models;
using CureCare.Web.Services.Common;
using CureCare.Web.Services.Contracts;

namespace CureCare.Web.Services.Implementations;

public class AuthApiService : IAuthApiService
{
    private const string ServiceName = "AuthService";
    private readonly HttpClient _httpClient;

    public AuthApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<ApiResult> RegisterAsync(
        AuthRegisterRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return ApiHttpHelper.ExecuteAsync(
            () => _httpClient.PostAsJsonAsync("api/Auth/Register", request, cancellationToken),
            ServiceName,
            cancellationToken);
    }

    public Task<ApiResult> RegisterAdminAsync(
        AuthRegisterRequestDto request,
        string adminSetupSecret,
        CancellationToken cancellationToken = default)
    {
        return ApiHttpHelper.ExecuteAsync(async () =>
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, "api/Auth/RegisterAdmin")
            {
                Content = JsonContent.Create(request, options: ApiHttpHelper.JsonOptions)
            };
            message.Headers.Add("X-Admin-Setup-Secret", adminSetupSecret);
            return await _httpClient.SendAsync(message, cancellationToken);
        }, ServiceName, cancellationToken);
    }

    public Task<ApiResult<LoginResponseModel>> LoginAsync(
        AuthLoginRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return ApiHttpHelper.ExecuteJsonAsync<LoginResponseModel>(
            () => _httpClient.PostAsJsonAsync("api/Auth/Login", request, cancellationToken),
            ServiceName,
            cancellationToken);
    }
}
