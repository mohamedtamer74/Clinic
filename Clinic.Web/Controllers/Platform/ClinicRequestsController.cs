using Clinic.Application.Services;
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
        if (ModelState.IsValid && await onboarding.SubmitAsync(model.ToApplicant(), model.PlanRevisionId, cancellationToken))
            return RedirectToAction(nameof(Submitted));

        model.Offers = await plans.GetPublicAsync(cancellationToken);
        if (model.SelectedOffer is null && (model.Offers.Count > 0 || model.PlanRevisionId.HasValue))
            ModelState.AddModelError(string.Empty, localization["ClinicPlanOfferChanged"]);
        return View(model);
    }

    [HttpGet("submitted")]
    public IActionResult Submitted() => View();
}
