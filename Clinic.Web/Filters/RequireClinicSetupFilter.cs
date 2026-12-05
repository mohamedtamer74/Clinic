using Clinic.Web.Controllers;
using Clinic.Web.Middlewares;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Clinic.Web.Filters;

public sealed class RequireClinicSetupFilter(
    IClinicBookingConfiguration configuration,
    IStringLocalizer<RequireClinicSetupFilter> localizer,
    ClinicPortalScope portal) : IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var http = context.HttpContext;
        if (context.ActionDescriptor is not ControllerActionDescriptor action ||
            portal.Enabled && action.ControllerTypeInfo.AsType() != typeof(AppointmentsController) ||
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
