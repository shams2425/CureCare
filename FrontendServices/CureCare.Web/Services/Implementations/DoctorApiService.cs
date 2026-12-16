using System.Net.Http.Json;
using CureCare.Web.Models;
using CureCare.Web.Services.Common;
using CureCare.Web.Services.Contracts;

namespace CureCare.Web.Services.Implementations;

public class DoctorApiService : IDoctorApiService
{
    private const string ServiceName = "DoctorService";
    private readonly HttpClient _httpClient;

    public DoctorApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<ApiResult<List<DoctorResponseViewModel>>> GetAllDoctorsAsync(
        CancellationToken cancellationToken = default)
    {
        return ApiHttpHelper.ExecuteJsonAsync<List<DoctorResponseViewModel>>(
            () => _httpClient.GetAsync("api/Doctor", cancellationToken),
            ServiceName,
            cancellationToken);
    }

    public async Task<ApiResult<List<DoctorResponseViewModel>>> GetApprovedActiveDoctorsAsync(
        CancellationToken cancellationToken = default)
    {
        var allResult = await GetAllDoctorsAsync(cancellationToken);
        if (!allResult.Succeeded || allResult.Data is null)
        {
            return allResult;
        }

        var approved = allResult.Data
            .Where(d => string.Equals(d.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase) && d.IsActive)
            .OrderBy(d => d.FullName)
            .ToList();

        return ApiResult<List<DoctorResponseViewModel>>.Success(approved);
    }

    public Task<ApiResult<List<DoctorResponseViewModel>>> SearchApprovedDoctorsAsync(
        string? name,
        string? specialization,
        string? city,
        CancellationToken cancellationToken = default)
    {
        // DoctorService /api/Doctor/search requires at least one non-empty filter;
        // when no filter is entered, load only Approved & Active doctors via GetAll.
        if (string.IsNullOrWhiteSpace(name) &&
            string.IsNullOrWhiteSpace(specialization) &&
            string.IsNullOrWhiteSpace(city))
        {
            return GetApprovedActiveDoctorsAsync(cancellationToken);
        }

        var queryParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(name))
            queryParts.Add($"name={Uri.EscapeDataString(name.Trim())}");
        if (!string.IsNullOrWhiteSpace(specialization))
            queryParts.Add($"specialization={Uri.EscapeDataString(specialization.Trim())}");
        if (!string.IsNullOrWhiteSpace(city))
            queryParts.Add($"city={Uri.EscapeDataString(city.Trim())}");

        var url = $"api/Doctor/search?{string.Join('&', queryParts)}";

        return ApiHttpHelper.ExecuteJsonAsync<List<DoctorResponseViewModel>>(
            () => _httpClient.GetAsync(url, cancellationToken),
            ServiceName,
            cancellationToken);
    }

    public Task<ApiResult<DoctorResponseViewModel>> GetDoctorByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return ApiHttpHelper.ExecuteJsonAsync<DoctorResponseViewModel>(
            () => _httpClient.GetAsync($"api/Doctor/{id}", cancellationToken),
            ServiceName,
            cancellationToken);
    }

    public Task<ApiResult<DoctorResponseViewModel>> GetDoctorByUserIdAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return ApiHttpHelper.ExecuteJsonAsync<DoctorResponseViewModel>(
            () => _httpClient.GetAsync($"api/Doctor/user/{userId}", cancellationToken),
            ServiceName,
            cancellationToken);
    }

    public async Task<ApiResult<DoctorResponseViewModel>> RegisterDoctorProfileAsync(
        CreateDoctorRequestDto request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync(
                "api/Doctor/register",
                request,
                ApiHttpHelper.JsonOptions,
                cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                // 201 Created (or 2xx): deserialize profile if returned, otherwise return an empty model
                var raw = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    try
                    {
                        var doctor = System.Text.Json.JsonSerializer.Deserialize<DoctorResponseViewModel>(
                            raw,
                            ApiHttpHelper.JsonOptions);

                        if (doctor is not null && doctor.Id != Guid.Empty)
                        {
                            return ApiResult<DoctorResponseViewModel>.Success(doctor, response.StatusCode);
                        }
                    }
                    catch (System.Text.Json.JsonException)
                    {
                        // Backend returned a non-profile 201 payload (e.g. message wrapper); treat as success
                    }
                }

                return ApiResult<DoctorResponseViewModel>.Success(new DoctorResponseViewModel
                {
                    FullName = request.FullName,
                    Email = request.Email,
                    PhoneNumber = request.PhoneNumber,
                    Qualification = request.Qualification,
                    Specialization = request.Specialization,
                    ExperienceYears = request.ExperienceYears,
                    ConsultationFee = request.ConsultationFee,
                    City = request.City,
                    ProfileImageUrl = request.ProfileImageUrl,
                    ApprovalStatus = "Pending",
                    IsActive = true
                }, response.StatusCode);
            }

            var (message, validationErrors) = await ApiHttpHelper.ExtractErrorAsync(response, cancellationToken);

            var friendlyMessage = response.StatusCode switch
            {
                System.Net.HttpStatusCode.BadRequest => string.IsNullOrWhiteSpace(message)
                    ? "Doctor registration details are invalid. Please check the form and try again."
                    : message,
                System.Net.HttpStatusCode.Conflict => string.IsNullOrWhiteSpace(message) || message.StartsWith("Request failed", StringComparison.OrdinalIgnoreCase)
                    ? "A doctor profile or account with this email already exists."
                    : message,
                System.Net.HttpStatusCode.BadGateway => string.IsNullOrWhiteSpace(message) || message.StartsWith("Request failed", StringComparison.OrdinalIgnoreCase)
                    ? "AuthService communication error while creating the doctor account. Please try again later."
                    : (message.Contains("AuthService", StringComparison.OrdinalIgnoreCase)
                        ? message
                        : $"AuthService communication error: {message}"),
                _ => message
            };

            return ApiResult<DoctorResponseViewModel>.Failure(
                friendlyMessage,
                response.StatusCode,
                validationErrors);
        }
        catch (HttpRequestException)
        {
            return ApiResult<DoctorResponseViewModel>.Failure(
                $"{ServiceName} is currently unavailable. Please ensure the service is running and try again.",
                isServiceUnavailable: true);
        }
        catch (TaskCanceledException)
        {
            return ApiResult<DoctorResponseViewModel>.Failure(
                $"{ServiceName} timed out while processing your request.",
                System.Net.HttpStatusCode.RequestTimeout,
                isServiceUnavailable: true);
        }
    }

    public Task<ApiResult<DoctorResponseViewModel>> UpdateDoctorAsync(
        Guid id,
        UpdateDoctorRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return ApiHttpHelper.ExecuteJsonAsync<DoctorResponseViewModel>(
            () => _httpClient.PutAsJsonAsync($"api/Doctor/{id}", request, cancellationToken),
            ServiceName,
            cancellationToken);
    }

    public Task<ApiResult> UpdateApprovalStatusAsync(
        Guid id,
        string status,
        CancellationToken cancellationToken = default)
    {
        var encodedStatus = Uri.EscapeDataString(status);
        return ApiHttpHelper.ExecuteAsync(
            () => _httpClient.PutAsync($"api/Doctor/{id}/approval-status?status={encodedStatus}", null, cancellationToken),
            ServiceName,
            cancellationToken);
    }
}
