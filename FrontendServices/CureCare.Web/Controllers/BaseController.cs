using System.Security.Claims;
using CureCare.Web.Services.Common;
using Microsoft.AspNetCore.Mvc;

namespace CureCare.Web.Controllers;

public abstract class BaseController : Controller
{
    protected int? CurrentAuthUserId
    {
        get
        {
            var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(raw, out var id) ? id : null;
        }
    }

    protected Guid? CurrentDoctorId
    {
        get
        {
            var raw = User.FindFirstValue("DoctorId");
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    protected string CurrentUserName =>
        User.Identity?.Name ?? "CureCare User";

    protected string CurrentUserEmail =>
        User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

    protected void ApplyApiErrors(ApiResult result)
    {
        if (result.ValidationErrors.Count > 0)
        {
            foreach (var entry in result.ValidationErrors)
            {
                foreach (var message in entry.Value)
                {
                    ModelState.AddModelError(entry.Key, message);
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(result.ErrorMessage))
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);
        }
    }
}
