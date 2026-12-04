namespace Clinic.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ClinicSetupController(
    IClinicBookingConfiguration configuration,
    IStringLocalizer<ClinicSetupController> localizer) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var mode = await configuration.GetModeAsync(cancellationToken);
        return View(new ClinicSetupViewModel(mode, mode.HasValue));
    }

    [HttpPost]
    public async Task<IActionResult> Save([FromForm] ClinicBookingMode? mode, CancellationToken cancellationToken)
    {
        if (mode is not (ClinicBookingMode.Queue or ClinicBookingMode.Timed) || !ModelState.IsValid)
        {
            ModelState.Remove(nameof(ClinicSetupViewModel.Mode));
            ModelState.AddModelError(nameof(ClinicSetupViewModel.Mode), localizer["ClinicSetupRequiredMode"].Value);
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View("Index", new ClinicSetupViewModel());
        }

        var savedMode = await configuration.InitializeAsync(mode.Value, cancellationToken);
        return savedMode == mode
            ? RedirectToAction(nameof(HomeController.Index), "Home")
            : RedirectToAction(nameof(Index));
    }
}
