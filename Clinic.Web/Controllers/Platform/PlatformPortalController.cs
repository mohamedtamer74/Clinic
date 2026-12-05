using Clinic.Application.Services;
using Clinic.Web.Middlewares;

namespace Clinic.Web.Controllers;

[Authorize(Roles = AppRoles.PlatformAdmin)]
public sealed class PlatformPortalController(IClinicOnboarding onboarding, ClinicPortalScope portal,
    IStringLocalizer<PlatformPortalController> localization) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int requestsPage = 1, int clinicsPage = 1, CancellationToken cancellationToken = default)
    {
        requestsPage = Math.Clamp(requestsPage, 1, 100_000);
        clinicsPage = Math.Clamp(clinicsPage, 1, 100_000);
        return View(new PlatformOnboardingViewModel(await onboarding.GetDashboardAsync(requestsPage, clinicsPage, cancellationToken),
            requestsPage, clinicsPage));
    }

    [HttpGet]
    public IActionResult Create() => Form(new ClinicCreationFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(ClinicCreationFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return Form(model);
        if (User.GetUserId() is not int actorId)
            return Forbid();

        var result = await onboarding.CreateAsync(model.ToApplicant(), model.Slug, actorId, cancellationToken);
        if (result.Error is null)
            return Invitation(result);

        ModelState.AddModelError(nameof(model.Slug), localization[result.Error]);
        return Form(model);
    }

    [HttpGet]
    public async Task<IActionResult> Approve(int id, CancellationToken cancellationToken)
    {
        var request = await onboarding.GetRequestAsync(id, cancellationToken);
        return request is null || request.ApprovedSlug is not null ? NotFound()
            : Form(new ClinicApprovalFormViewModel { RequestId = id, Request = request });
    }

    [HttpPost]
    public async Task<IActionResult> Approve(ClinicApprovalFormViewModel model, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not int actorId)
            return Forbid();
        if (ModelState.IsValid)
        {
            var result = await onboarding.ApproveAsync(model.RequestId, model.Slug, actorId, cancellationToken);
            if (result.Error is null)
                return Invitation(result);
            if (result.Error is "ClinicRequestNotPending" or "WorkflowChanged")
                return ReturnToDashboard(result.Error);

            ModelState.AddModelError(nameof(model.Slug), localization[result.Error]);
        }

        model.Request = await onboarding.GetRequestAsync(model.RequestId, cancellationToken);
        return model.Request is null ? NotFound() : Form(model);
    }

    [HttpPost]
    public async Task<IActionResult> Reissue(int id, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not int actorId)
            return Forbid();

        var result = await onboarding.ReissueAsync(id, actorId, cancellationToken);
        return result.Error is null ? Invitation(result) : ReturnToDashboard(result.Error);
    }

    private IActionResult Form(ClinicCreationFormViewModel model) => Request.Headers["X-Requested-With"] == "XMLHttpRequest"
        ? PartialView("_CreateForm", model) : View("Create", model);

    private IActionResult Form(ClinicApprovalFormViewModel model) => Request.Headers["X-Requested-With"] == "XMLHttpRequest"
        ? PartialView("_ApproveForm", model) : View("Approve", model);

    private ViewResult Invitation(ClinicInvitationResult result)
    {
        var path = portal.ApplicationPath.Add($"/clinic/{result.Slug}");
        return View("Invitation", new ClinicInvitationViewModel(
            path.Add("/activate").Value + "#" + result.Token, path.Add("/login").Value!, result.ExpiresAtUtc!.Value));
    }

    private IActionResult ReturnToDashboard(string error)
    {
        TempData["ErrorMessage"] = localization[error].Value;
        return RedirectToAction(nameof(Index));
    }
}
