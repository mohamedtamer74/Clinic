using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;

namespace Clinic.Web.Filters;

public class WorkflowConcurrencyFilter(IStringLocalizer<Appointment> localizer) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        for (Exception? error = context.Exception; error is not null; error = error.InnerException)
        {
            if (!IsConflict(error))
                continue;

            context.Result = new ConflictObjectResult(localizer["WorkflowChanged"].Value);
            context.ExceptionHandled = true;
            return;
        }
    }

    private static bool IsConflict(Exception error) =>
        error is DbUpdateConcurrencyException or SqlException { Number: 1205 } ||
        error is SqlException { Number: 2601 or 2627 } duplicate &&
        (duplicate.Message.Contains("IX_Appointments_ActiveTimedSlot", StringComparison.Ordinal) ||
         duplicate.Message.Contains("IX_DeviceBookings_ReservedStart", StringComparison.Ordinal) ||
         duplicate.Message.Contains("IX_BillableServices_Name", StringComparison.Ordinal) ||
         duplicate.Message.Contains("IX_ClinicDevices_Name", StringComparison.Ordinal));
}
