using System.Net.Http.Json;
using CureCare.Web.Models;
using CureCare.Web.Services.Common;
using CureCare.Web.Services.Contracts;

namespace CureCare.Web.Services.Implementations;

public class PatientApiService : IPatientApiService
{
    private const string ServiceName = "PatientService";
    private readonly HttpClient _httpClient;

    public PatientApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<ApiResult<List<PatientResponseViewModel>>> GetAllPatientsAsync(
        CancellationToken cancellationToken = default)
    {
        return ApiHttpHelper.ExecuteJsonAsync<List<PatientResponseViewModel>>(
            () => _httpClient.GetAsync("api/Patient", cancellationToken),
            ServiceName,
            cancellationToken);
    }

    public Task<ApiResult<PatientResponseViewModel>> GetPatientByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return ApiHttpHelper.ExecuteJsonAsync<PatientResponseViewModel>(
            () => _httpClient.GetAsync($"api/Patient/{id}", cancellationToken),
            ServiceName,
            cancellationToken);
    }

    public Task<ApiResult<PatientResponseViewModel>> CreatePatientAsync(
        CreatePatientViewModel request,
        CancellationToken cancellationToken = default)
    {
        return ApiHttpHelper.ExecuteJsonAsync<PatientResponseViewModel>(
            () => _httpClient.PostAsJsonAsync("api/Patient", request, cancellationToken),
            ServiceName,
            cancellationToken);
    }

    public Task<ApiResult<PatientResponseViewModel>> UpdatePatientAsync(
        Guid id,
        UpdatePatientViewModel request,
        CancellationToken cancellationToken = default)
    {
        return ApiHttpHelper.ExecuteJsonAsync<PatientResponseViewModel>(
            () => _httpClient.PutAsJsonAsync($"api/Patient/{id}", request, cancellationToken),
            ServiceName,
            cancellationToken);
    }

    public Task<ApiResult> DeletePatientAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return ApiHttpHelper.ExecuteAsync(
            () => _httpClient.DeleteAsync($"api/Patient/{id}", cancellationToken),
            ServiceName,
            cancellationToken);
    }
}
