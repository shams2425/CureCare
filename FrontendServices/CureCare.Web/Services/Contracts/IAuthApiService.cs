using CureCare.Web.Models;
using CureCare.Web.Services.Common;

namespace CureCare.Web.Services.Contracts;

public interface IAuthApiService
{
    Task<ApiResult> RegisterAsync(AuthRegisterRequestDto request, CancellationToken cancellationToken = default);
    Task<ApiResult> RegisterAdminAsync(AuthRegisterRequestDto request, string adminSetupSecret, CancellationToken cancellationToken = default);
    Task<ApiResult<LoginResponseModel>> LoginAsync(AuthLoginRequestDto request, CancellationToken cancellationToken = default);
}
