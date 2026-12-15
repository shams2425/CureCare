using System.Net.Http.Json;
using CureCare.Web.Models;
using CureCare.Web.Services.Common;
using CureCare.Web.Services.Contracts;

namespace CureCare.Web.Services.Implementations;

/// <summary>
/// Typed HttpClient ready for the upcoming AppointmentService microservice and API Gateway.
/// Returns explicit IntegrationPending state when AppointmentService is not configured yet
/// rather than inventing fake backend data.
/// </summary>
public class AppointmentApiService : IAppointmentApiService
{
    private const string ServiceName = "AppointmentService";
    private const string PendingMessage =
        "AppointmentService backend microservice is pending integration. Configure ApiEndpoints:Services:AppointmentBaseUrl (or enable the API Gateway) in appsettings.json once the service is deployed.";

    private readonly HttpClient _httpClient;

    public AppointmentApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public bool IsConfigured => _httpClient.BaseAddress is not null;

    public async Task<ApiResult<List<AppointmentViewModel>>> GetAllAppointmentsAsync(
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
            return PendingResult<List<AppointmentViewModel>>();

        return await ApiHttpHelper.ExecuteJsonAsync<List<AppointmentViewModel>>(
            () => _httpClient.GetAsync("api/Appointment", cancellationToken),
            ServiceName,
            cancellationToken);
    }

    public async Task<ApiResult<List<AppointmentViewModel>>> GetPatientAppointmentsAsync(
        Guid? patientId,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
            return PendingResult<List<AppointmentViewModel>>();

        var endpoint = patientId.HasValue
            ? $"api/Appointment/patient/{patientId.Value}"
            : "api/Appointment/my";

        return await ApiHttpHelper.ExecuteJsonAsync<List<AppointmentViewModel>>(
            () => _httpClient.GetAsync(endpoint, cancellationToken),
            ServiceName,
            cancellationToken);
    }

    public async Task<ApiResult<List<AppointmentViewModel>>> GetDoctorAppointmentsAsync(
        Guid doctorId,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
            return PendingResult<List<AppointmentViewModel>>();

        return await ApiHttpHelper.ExecuteJsonAsync<List<AppointmentViewModel>>(
            () => _httpClient.GetAsync($"api/Appointment/doctor/{doctorId}", cancellationToken),
            ServiceName,
            cancellationToken);
    }

    public async Task<ApiResult<AppointmentViewModel>> CreateAppointmentAsync(
        BookAppointmentViewModel request,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
            return PendingResult<AppointmentViewModel>();

        return await ApiHttpHelper.ExecuteJsonAsync<AppointmentViewModel>(
            () => _httpClient.PostAsJsonAsync("api/Appointment", request, cancellationToken),
            ServiceName,
            cancellationToken);
    }

    public async Task<ApiResult> UpdateAppointmentStatusAsync(
        Guid appointmentId,
        string status,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return ApiResult.Failure(PendingMessage, isIntegrationPending: true);
        }

        return await ApiHttpHelper.ExecuteAsync(
            () => _httpClient.PutAsync($"api/Appointment/{appointmentId}/status?status={Uri.EscapeDataString(status)}", null, cancellationToken),
            ServiceName,
            cancellationToken);
    }

    private static ApiResult<T> PendingResult<T>() =>
        ApiResult<T>.Failure(PendingMessage, isIntegrationPending: true);
}
