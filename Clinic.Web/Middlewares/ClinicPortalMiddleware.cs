using Clinic.Web.Controllers;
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
            var portalRequest = new PathString(separator < 0 || separator == path.Length - 1 ? "/Patients" : path[separator..]);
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
                : controller == typeof(AuthenticationController) || controller == typeof(PatientsController) || controller == typeof(ClinicActivationController);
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
