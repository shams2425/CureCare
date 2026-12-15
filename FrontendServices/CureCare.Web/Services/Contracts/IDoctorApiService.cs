using CureCare.Web.Models;
using CureCare.Web.Services.Common;

namespace CureCare.Web.Services.Contracts;

public interface IDoctorApiService
{
    Task<ApiResult<List<DoctorResponseViewModel>>> GetAllDoctorsAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<List<DoctorResponseViewModel>>> GetApprovedActiveDoctorsAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<List<DoctorResponseViewModel>>> SearchApprovedDoctorsAsync(
        string? name,
        string? specialization,
        string? city,
        CancellationToken cancellationToken = default);
    Task<ApiResult<DoctorResponseViewModel>> GetDoctorByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult<DoctorResponseViewModel>> GetDoctorByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<ApiResult<DoctorResponseViewModel>> RegisterDoctorProfileAsync(CreateDoctorRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult<DoctorResponseViewModel>> UpdateDoctorAsync(Guid id, UpdateDoctorRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult> UpdateApprovalStatusAsync(Guid id, string status, CancellationToken cancellationToken = default);
}
