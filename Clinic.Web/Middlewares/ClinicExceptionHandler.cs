using Microsoft.AspNetCore.Diagnostics;

namespace Clinic.Web.Middlewares;

public sealed class ClinicExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        const int status = StatusCodes.Status500InternalServerError;
        context.Response.StatusCode = status;
        var problem = new ProblemDetails { Status = status, Title = "An unexpected error occurred." };

        if (!await problemDetailsService.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem }))
            await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken: cancellationToken);

        return true;
    }
}
