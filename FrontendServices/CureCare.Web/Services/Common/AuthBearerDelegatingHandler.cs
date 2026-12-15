using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication;

namespace CureCare.Web.Services.Common;

/// <summary>
/// DelegatingHandler prepared for future JWT authentication.
/// When AuthService issues a JWT and it is stored in AuthenticationProperties
/// under "access_token", outgoing microservice requests automatically carry
/// the Authorization: Bearer header.
/// </summary>
public class AuthBearerDelegatingHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuthBearerDelegatingHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var context = _httpContextAccessor.HttpContext;
        if (context?.User.Identity?.IsAuthenticated == true)
        {
            var token = await context.GetTokenAsync("CureCareCookie", "access_token");
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
