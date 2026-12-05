using Clinic.Application.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;

namespace Clinic.Web.Controllers;

[AllowAnonymous]
[Route("clinic-request")]
public sealed class ClinicRequestsController(IClinicOnboarding onboarding, IClinicPlanCatalog plans,
    IStringLocalizer<ClinicRequestsController> localization) : Controller
{
    [HttpGet("", Name = "clinic-request")]
    public async Task<IActionResult> Index(int? planVersionId, CancellationToken cancellationToken)
    {
        var offers = await plans.GetPublicAsync(cancellationToken);
        var model = new PublicClinicRequestViewModel { Offers = offers, PlanRevisionId = planVersionId };
        if (planVersionId.HasValue && model.SelectedOffer is null)
            ModelState.AddModelError(string.Empty, localization["ClinicPlanOfferChanged"]);
        return View(model);
    }

    [HttpPost("")]
    [EnableRateLimiting("clinic-request")]
    public async Task<IActionResult> Index(PublicClinicRequestViewModel model, CancellationToken cancellationToken)
    {
        var modal = Request.Headers["X-Requested-With"] == "XMLHttpRequest";
        if (ModelState.IsValid)
        {
            if (await onboarding.SubmitAsync(model.ToApplicant(), model.PlanRevisionId, cancellationToken))
                return modal ? PartialView("_RequestReceived") : RedirectToAction(nameof(Submitted));

            ModelState.AddModelError(string.Empty, localization["ClinicPlanOfferChanged"]);
        }
        model.Offers = await plans.GetPublicAsync(cancellationToken);
        if (!modal)
            return View(model);

        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return PartialView("_RequestForm", model);
    }

    [HttpGet("form")]
    public async Task<IActionResult> Form(int planVersionId, CancellationToken cancellationToken)
    {
        var offers = await plans.GetPublicAsync(cancellationToken);
        var model = new PublicClinicRequestViewModel { Offers = offers, PlanRevisionId = planVersionId };
        if (model.SelectedOffer is null)
        {
            ModelState.AddModelError(string.Empty, localization["ClinicPlanOfferChanged"]);
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        }
        return PartialView("_RequestForm", model);
    }

    [HttpPost("language")]
    public IActionResult Language(string language, int? planVersionId)
    {
        if (language is not ("ar" or "en"))
            return BadRequest();

        Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(language)),
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, HttpOnly = true,
                SameSite = SameSiteMode.Lax, Secure = Request.IsHttps, Path = Request.PathBase.HasValue ? Request.PathBase.Value : "/" });
        return RedirectToAction(nameof(Index), new { planVersionId });
    }

    [HttpGet("submitted")]
    public IActionResult Submitted() => View();
}
