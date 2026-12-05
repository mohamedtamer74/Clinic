using Clinic.Application.Services;
using Clinic.Web.Controllers;
using Clinic.Web.Controllers.Prescriptions;
using Clinic.Web.Middlewares;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Clinic.Web.Filters;

public sealed class ClinicBookingsAccessFilter(ClinicPortalScope portal, IClinicSubscriptionAccess access) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (!portal.Enabled || context.HttpContext.User.Identity?.IsAuthenticated != true ||
            context.ActionDescriptor is not ControllerActionDescriptor action)
            return;

        var controller = action.ControllerTypeInfo.AsType();
        var isReport = controller == typeof(ReportsController);
        var isInvoice = controller == typeof(InvoicesController);
        var isMedical = controller == typeof(VisitsController) || controller == typeof(PrescriptionsController);
        var isQueue = controller == typeof(AppointmentsController) && action.ActionName is
            nameof(AppointmentsController.Queue) or nameof(AppointmentsController.GetQueue) or nameof(AppointmentsController.CallNext) or
            nameof(AppointmentsController.Skip) or nameof(AppointmentsController.Resume) or nameof(AppointmentsController.MarkAsNoShow);
        var isCheckIn = controller == typeof(AppointmentsController) && action.ActionName == nameof(AppointmentsController.CheckIn);
        if (controller != typeof(AppointmentsController) && controller != typeof(DoctorsController) &&
            controller != typeof(SpecialtiesController) && controller != typeof(ClinicSetupController) && !isReport && !isInvoice && !isMedical)
            return;

        var user = context.HttpContext.User;
        var allowedRole = user.IsInRole(AppRoles.Admin) ||
            (controller == typeof(AppointmentsController) || isReport || isInvoice) && user.IsInRole(AppRoles.Assistant);
        if (isMedical || isQueue || isCheckIn)
        {
            var medical = await access.GetAsync(ClinicPlanModule.ClinicalRecords, context.HttpContext.RequestAborted);
            var read = action.ActionName is "Index" or "List" or "Details" or "Print" or "GetDoctorsForFilter" or
                nameof(AppointmentsController.Queue) or nameof(AppointmentsController.GetQueue);
            var reception = user.IsInRole(AppRoles.Admin) || user.IsInRole(AppRoles.Assistant);
            var roleAllowed = isQueue ? user.IsInRole(AppRoles.Doctor) :
                isCheckIn ? reception : reception || user.IsInRole(AppRoles.Doctor);
            if (!roleAllowed || medical == ClinicModuleAccess.None || medical == ClinicModuleAccess.ReadOnly && !read)
                context.Result = new ForbidResult();
            return;
        }
        if (isInvoice)
        {
            var billing = await access.GetAsync(ClinicPlanModule.Billing, context.HttpContext.RequestAborted);
            if (!allowedRole || billing == ClinicModuleAccess.None ||
                billing == ClinicModuleAccess.ReadOnly && action.ActionName is not (nameof(InvoicesController.Index) or
                    nameof(InvoicesController.List) or nameof(InvoicesController.History) or nameof(InvoicesController.Export) or
                    nameof(InvoicesController.GetDoctorsForFilter)))
                context.Result = new ForbidResult();
            return;
        }
        var level = await access.GetAsync(ClinicPlanModule.Appointments, context.HttpContext.RequestAborted);
        if (isReport)
        {
            if (!allowedRole || level == ClinicModuleAccess.None ||
                await access.GetAsync(ClinicPlanModule.Reports, context.HttpContext.RequestAborted) == ClinicModuleAccess.None)
                context.Result = new ForbidResult();
            return;
        }

        var readOnly = HttpMethods.IsGet(context.HttpContext.Request.Method) &&
            action.ActionName is not (nameof(AppointmentsController.Create) or nameof(AppointmentsController.Reschedule) or nameof(AppointmentsController.SearchPhoneModal))
            || controller == typeof(AppointmentsController) && action.ActionName == nameof(AppointmentsController.List);

        if (!allowedRole || level == ClinicModuleAccess.None || level == ClinicModuleAccess.ReadOnly && !readOnly)
            context.Result = new ForbidResult();
    }
}
