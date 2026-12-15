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

    public Task<ApiResult<DoctorResponseViewModel>> RegisterDoctorProfileAsync(
        CreateDoctorRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return ApiHttpHelper.ExecuteJsonAsync<DoctorResponseViewModel>(
            () => _httpClient.PostAsJsonAsync("api/Doctor/register", request, cancellationToken),
            ServiceName,
            cancellationToken);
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
