using Microsoft.AspNetCore.Localization;
using System.Globalization;

namespace Clinic.Web.Middlewares;

public class RequestCultureMiddleware
{
    private readonly RequestDelegate _next;

    public RequestCultureMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var currentLanguage = context.Request.Cookies[CookieRequestCultureProvider.DefaultCookieName];
        if (string.IsNullOrEmpty(currentLanguage))
        {
            var browserLanguage = context.Request.Headers.AcceptLanguage.ToString();
            var culture = browserLanguage.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? "ar" : "en";

            var requestCulture = new RequestCulture(culture, culture);
            context.Features.Set<IRequestCultureFeature>(new RequestCultureFeature(requestCulture, null));

            CultureInfo.CurrentCulture = new CultureInfo(culture);
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
        }

        await _next(context);
    }
}
