using Clinic.Application.Services;
using Clinic.Web.Middlewares;

namespace Clinic.Web.Controllers;

[AllowAnonymous]
[Route("activate")]
public sealed class ClinicActivationController(IClinicOnboarding onboarding, ClinicPortalScope portal,
    IStringLocalizer<ClinicActivationController> localization) : Controller
{
    [HttpGet]
    public IActionResult Index() => View(new ClinicActivationFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Index(ClinicActivationFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await onboarding.ActivateAsync(model.Token, model.Password, cancellationToken);
        if (result.Succeeded)
        {
            TempData["Message"] = localization["ClinicActivationSuccess"].Value;
            return LocalRedirect(portal.LoginPath);
        }

        foreach (var code in result.Errors)
        {
            var message = code.StartsWith("Password", StringComparison.Ordinal) ? "ClinicOwnerPasswordPolicy" : code;
            ModelState.AddModelError(string.Empty, localization[message].Value is { Length: > 0 } detail
                ? detail : localization["ClinicActivationFailed"].Value);
        }
        return View(model);
    }
}
