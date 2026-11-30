using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Clinic.Web.Helpers
{
    [HtmlTargetElement("li", Attributes = "active-when")]
    public class ActiveTag : TagHelper
    {
        public string? activeWhen { get; set; }
        public string? activeWhenAction { get; set; }

        [ViewContext]
        [HtmlAttributeNotBound]
        public ViewContext? ViewContextData { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            if (string.IsNullOrEmpty(activeWhen)) return;

            var currentController = ViewContextData?.RouteData.Values["controller"]?.ToString() ?? string.Empty;
            var currentAction = ViewContextData?.RouteData.Values["action"]?.ToString() ?? string.Empty;

            bool controllerMatch = currentController.Equals(activeWhen, StringComparison.OrdinalIgnoreCase);

            // If active-when-action is specified, require both controller AND action to match
            bool isActive = controllerMatch &&
                (string.IsNullOrEmpty(activeWhenAction) || currentAction.Equals(activeWhenAction, StringComparison.OrdinalIgnoreCase));

            if (isActive)
            {
                var existing = output.Attributes["class"]?.Value?.ToString() ?? "";
                var activeClasses = string.IsNullOrEmpty(activeWhenAction) ? "active open" : "active";

                if (output.Attributes.ContainsName("class"))
                {
                    output.Attributes.SetAttribute("class", $"{existing} {activeClasses}".Trim());
                }
                else
                {
                    output.Attributes.SetAttribute("class", activeClasses);
                }
            }
        }
    }

    [HtmlTargetElement("li", Attributes = "active-when-group")]
    public class ActiveWhenGroupTagHelper : TagHelper
    {
        public string? ActiveWhenGroup { get; set; }

        [ViewContext]
        [HtmlAttributeNotBound]
        public ViewContext? ViewContext { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            var currentController = ViewContext?.RouteData.Values["controller"]?.ToString() ?? "";
            var controllers = (ActiveWhenGroup ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (controllers.Contains(currentController, StringComparer.OrdinalIgnoreCase))
            {
                var existingClass = output.Attributes["class"]?.Value?.ToString() ?? "";
                output.Attributes.SetAttribute("class", $"{existingClass} active open".Trim());
            }
        }
    }

}