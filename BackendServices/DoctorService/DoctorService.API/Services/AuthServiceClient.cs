
using System.Net.Http.Json;
using DoctorService.BusinessLogicLayer.DTOs;

namespace DoctorService.API.Services;

public class AuthServiceClient
{
    private readonly HttpClient _httpClient;

    public AuthServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    // Register Doctor account through AuthService.
    public async Task<AuthRegisterDoctorResponseDto> RegisterDoctorAsync(AuthRegisterDoctorRequestDto request)
    {
        var response = await _httpClient.PostAsJsonAsync("api/Auth/RegisterDoctor",request);

        if (!response.IsSuccessStatusCode)
        {
            var errorMessage = await response.Content.ReadAsStringAsync();

            throw new HttpRequestException($"AuthService registration failed: {errorMessage}");
        }

        var result = await response.Content.ReadFromJsonAsync<AuthRegisterDoctorResponseDto>();

        return result ?? throw new InvalidOperationException("AuthService returned an empty response.");
    }
}
