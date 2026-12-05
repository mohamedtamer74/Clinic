using Clinic.Web.Controllers;
using Clinic.Web.Controllers.Prescriptions;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace Clinic.Web.Middlewares;

public sealed class ClinicPortalMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ClinicPortalScope scope)
    {
        scope.ApplicationPath = context.Request.PathBase;
        if (scope.Enabled && HttpMethods.IsGet(context.Request.Method) && context.Request.Path == "/")
        {
            context.Response.Redirect(scope.ApplicationPath.Add("/clinic-request"));
            return;
        }

        if (scope.Enabled && context.Request.Path.StartsWithSegments("/clinic", out var remaining))
        {
            var path = remaining.Value ?? string.Empty;
            var separator = path.Length > 1 ? path.IndexOf('/', 1) : -1;
            var segment = separator < 0 ? path : path[..separator];
            var slug = segment.TrimStart('/').ToLowerInvariant();
            if (!ClinicTenant.IsValidSlug(slug))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            var portalPath = context.Request.PathBase.Add("/clinic" + segment);
            var portalRequest = new PathString(separator < 0 || separator == path.Length - 1 ? "/Home" : path[separator..]);
            if (IsPublicAsset(portalRequest))
            {
                context.Request.PathBase = portalPath;
                context.Request.Path = portalRequest;
                await next(context);
                return;
            }

            var database = context.RequestServices.GetRequiredService<ApplicationDbContext>();
            var clinic = await database.ClinicTenants.AsNoTracking()
                .SingleOrDefaultAsync(c => c.Slug == slug, context.RequestAborted);
            if (clinic is null)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            scope.SelectClinic(clinic, portalPath);
            context.Request.PathBase = portalPath;
            context.Request.Path = portalRequest;
        }
        else if (scope.Enabled && context.Request.Path.StartsWithSegments("/platform", out var platformPath))
        {
            var portalPath = context.Request.PathBase.Add("/platform");
            scope.SelectPlatform(portalPath);
            context.Request.PathBase = portalPath;
            context.Request.Path = platformPath.HasValue && platformPath != "/" ? platformPath : "/PlatformPortal";
        }

        await next(context);
    }

    private static bool IsPublicAsset(PathString path) =>
        path.StartsWithSegments("/assets") || path.StartsWithSegments("/css") ||
        path.StartsWithSegments("/js") || path.StartsWithSegments("/lib");

    internal static async Task RestrictEndpointsAsync(HttpContext context, RequestDelegate next)
    {
        var scope = context.RequestServices.GetRequiredService<ClinicPortalScope>();
        if (context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>() is { } action)
        {
            var controller = action.ControllerTypeInfo.AsType();
            var allowed = !scope.Enabled
                ? controller != typeof(PlatformPortalController) && controller != typeof(ClinicPlansController) &&
                    controller != typeof(ClinicRequestsController) && controller != typeof(ClinicActivationController)
                : scope.IsPlatform ? controller == typeof(AuthenticationController) || controller == typeof(PlatformPortalController) || controller == typeof(ClinicPlansController)
                : scope.Clinic is null ? controller == typeof(ClinicRequestsController)
                : controller == typeof(AuthenticationController) || controller == typeof(PatientsController) || controller == typeof(ClinicActivationController)
                    || controller == typeof(HomeController) && action.ActionName == nameof(HomeController.Index)
                    || controller == typeof(DashboardController)
                    || controller == typeof(ProfileController) && action.ActionName is nameof(ProfileController.Me) or nameof(ProfileController.EditProfile)
                    || controller == typeof(DoctorsController) || controller == typeof(SpecialtiesController)
                    || controller == typeof(UsersController) && action.ActionName is
                        nameof(UsersController.Index) or nameof(UsersController.Create) or nameof(UsersController.Edit) or
                        nameof(UsersController.Delete) or nameof(UsersController.Restore) or
                        nameof(UsersController.AllowUserName) or nameof(UsersController.AllowPhoneNumber)
                    || controller == typeof(ReportsController) && action.ActionName is
                        nameof(ReportsController.AppointmentsReport) or nameof(ReportsController.AppointmentsList)
                    || controller == typeof(InvoicesController) && action.ActionName is
                        nameof(InvoicesController.Index) or nameof(InvoicesController.List) or nameof(InvoicesController.Create) or
                        nameof(InvoicesController.GetDoctorsForFilter) or nameof(InvoicesController.GetPatientAppointments) or
                        nameof(InvoicesController.MarkAsPaid) or nameof(InvoicesController.MarkAsRefunded) or
                        nameof(InvoicesController.History) or nameof(InvoicesController.Export)
                    || controller == typeof(VisitsController) && action.ActionName is
                        nameof(VisitsController.Index) or nameof(VisitsController.List) or nameof(VisitsController.Details) or
                        nameof(VisitsController.Checkup) or nameof(VisitsController.GetDoctorsForFilter)
                    || controller == typeof(PrescriptionsController) && action.ActionName is
                        nameof(PrescriptionsController.Index) or nameof(PrescriptionsController.List) or
                        nameof(PrescriptionsController.Print) or nameof(PrescriptionsController.Create) or
                        nameof(PrescriptionsController.GetDoctorsForFilter)
                    || controller == typeof(ClinicSetupController) && action.ActionName is nameof(ClinicSetupController.Index) or nameof(ClinicSetupController.Save)
                    || controller == typeof(AppointmentsController) && action.ActionName is
                        nameof(AppointmentsController.Index) or nameof(AppointmentsController.List) or nameof(AppointmentsController.Details) or
                        nameof(AppointmentsController.Create) or nameof(AppointmentsController.GetAvailableDays) or nameof(AppointmentsController.GetAvailableTimes) or
                        nameof(AppointmentsController.GetDoctorsForFilter) or nameof(AppointmentsController.SearchByPhone) or
                        nameof(AppointmentsController.SearchPhoneModal) or nameof(AppointmentsController.Cancel) or nameof(AppointmentsController.Reschedule) or
                        nameof(AppointmentsController.CheckIn) or nameof(AppointmentsController.Queue) or nameof(AppointmentsController.GetQueue) or
                        nameof(AppointmentsController.CallNext) or nameof(AppointmentsController.Skip) or nameof(AppointmentsController.Resume) or
                        nameof(AppointmentsController.MarkAsNoShow);
            if (!allowed)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            if (scope.Enabled)
            {
                context.Response.Headers.CacheControl = "no-store";
                context.Response.Headers["Referrer-Policy"] = "no-referrer";
            }
        }

        await next(context);
    }
}
