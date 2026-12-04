using Clinic.Web.Controllers;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Clinic.Web.Filters;

public sealed class RequireClinicSetupFilter(
    IClinicBookingConfiguration configuration,
    IStringLocalizer<RequireClinicSetupFilter> localizer) : IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var http = context.HttpContext;
        if (context.ActionDescriptor is not ControllerActionDescriptor action ||
            action.ControllerTypeInfo.AsType() == typeof(AuthenticationController) ||
            action.ControllerTypeInfo.AsType() == typeof(ClinicSetupController) ||
            http.User.Identity?.IsAuthenticated != true ||
            await configuration.GetModeAsync(http.RequestAborted) is not null)
        {
            await next();
            return;
        }

        http.Response.Headers.CacheControl = "no-store";
        var isAdmin = http.User.IsInRole(AppRoles.Admin);
        if (!HttpMethods.IsGet(http.Request.Method) || action.ControllerTypeInfo.IsDefined(typeof(ApiControllerAttribute), inherit: true))
        {
            var status = isAdmin ? StatusCodes.Status409Conflict : StatusCodes.Status403Forbidden;
            context.Result = new ObjectResult(new ProblemDetails
            {
                Status = status,
                Title = localizer["ClinicSetupPendingTitle"].Value
            }) { StatusCode = status };
            return;
        }

        context.Result = isAdmin
            ? new RedirectToActionResult(nameof(ClinicSetupController.Index), "ClinicSetup", null)
            : new ViewResult
            {
                ViewName = "~/Views/ClinicSetup/Pending.cshtml",
                StatusCode = StatusCodes.Status403Forbidden
            };
    }
}
