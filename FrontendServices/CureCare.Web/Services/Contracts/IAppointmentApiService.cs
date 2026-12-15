using CureCare.Web.Models;
using CureCare.Web.Services.Common;

namespace CureCare.Web.Services.Contracts;

/// <summary>
/// Typed client contract for the upcoming AppointmentService microservice.
/// </summary>
public interface IAppointmentApiService
{
    bool IsConfigured { get; }
    Task<ApiResult<List<AppointmentViewModel>>> GetAllAppointmentsAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<List<AppointmentViewModel>>> GetPatientAppointmentsAsync(Guid? patientId, CancellationToken cancellationToken = default);
    Task<ApiResult<List<AppointmentViewModel>>> GetDoctorAppointmentsAsync(Guid doctorId, CancellationToken cancellationToken = default);
    Task<ApiResult<AppointmentViewModel>> CreateAppointmentAsync(BookAppointmentViewModel request, CancellationToken cancellationToken = default);
    Task<ApiResult> UpdateAppointmentStatusAsync(Guid appointmentId, string status, CancellationToken cancellationToken = default);
}
