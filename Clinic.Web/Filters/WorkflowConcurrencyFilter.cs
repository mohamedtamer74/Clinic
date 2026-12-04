using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;

namespace Clinic.Web.Filters;

public class WorkflowConcurrencyFilter(IStringLocalizer<Appointment> localizer) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is DbUpdateConcurrencyException ||
            context.Exception is SqlException { Number: 1205 } ||
            context.Exception is DbUpdateException { InnerException: SqlException { Number: 1205 } } ||
            context.Exception is DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } duplicate } &&
            duplicate.Message.Contains("IX_Appointments_ActiveTimedSlot", StringComparison.Ordinal))
        {
            context.Result = new ConflictObjectResult(localizer["WorkflowChanged"].Value);
            context.ExceptionHandled = true;
        }
    }
}
