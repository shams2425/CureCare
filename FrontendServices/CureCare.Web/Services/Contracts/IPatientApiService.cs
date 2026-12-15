using CureCare.Web.Models;
using CureCare.Web.Services.Common;

namespace CureCare.Web.Services.Contracts;

public interface IPatientApiService
{
    Task<ApiResult<List<PatientResponseViewModel>>> GetAllPatientsAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<PatientResponseViewModel>> GetPatientByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult<PatientResponseViewModel>> CreatePatientAsync(CreatePatientViewModel request, CancellationToken cancellationToken = default);
    Task<ApiResult<PatientResponseViewModel>> UpdatePatientAsync(Guid id, UpdatePatientViewModel request, CancellationToken cancellationToken = default);
    Task<ApiResult> DeletePatientAsync(Guid id, CancellationToken cancellationToken = default);
}
