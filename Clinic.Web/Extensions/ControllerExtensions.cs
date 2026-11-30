using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Clinic.Web.Extensions;

public static class ControllerExtensions
{
    // بدل ما تكتب اتش تي ام ال في كل مرة في الجافا سكريبت، تقدر ترندر الفيو في السيرفر وترجعها ك سترينج
    public static async Task<string> RenderPartialViewAsync(this Controller controller, string viewName, object model)
    {
        controller.ViewData.Model = model;

        var viewEngine = controller.HttpContext.RequestServices.GetRequiredService<ICompositeViewEngine>();
        var viewResult = viewEngine.FindView(controller.ControllerContext, viewName, isMainPage: false);

        if (!viewResult.Success)
            throw new InvalidOperationException($"View '{viewName}' not found.");

        await using var writer = new StringWriter();
        var viewContext = new ViewContext(
            controller.ControllerContext,
            viewResult.View,
            controller.ViewData,
            controller.TempData,
            writer,
            new HtmlHelperOptions());

        await viewResult.View.RenderAsync(viewContext);
        return writer.ToString();
    }
}
