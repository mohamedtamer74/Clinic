using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Text;

namespace Clinic.Infrastructure.Filters;

public class ValidateModelStateAttribute : ActionFilterAttribute
{
    public bool ReturnBadRequest { get; set; } = true;

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (ReturnBadRequest && !context.ModelState.IsValid)
        {
            StringBuilder sb = new StringBuilder();


            var errors = context.ModelState.Values.SelectMany(x => x.Errors.Select(y => y.ErrorMessage));

            foreach (var error in errors)
                sb.AppendLine(error);


            var result = new ObjectResult(sb.ToString())
            {
                StatusCode = 400
            };
            context.Result = result;
        }
        base.OnActionExecuting(context);
    }
}
