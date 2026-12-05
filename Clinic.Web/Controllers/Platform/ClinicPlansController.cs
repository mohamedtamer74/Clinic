using System.Globalization;
using Clinic.Application.Services;

namespace Clinic.Web.Controllers;

[Authorize(Roles = AppRoles.PlatformAdmin)]
public sealed class ClinicPlansController(IClinicPlanCatalog plans, IStringLocalizer<ClinicPlansController> localization) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await plans.GetAllAsync(cancellationToken));

    [HttpGet]
    public IActionResult Create() => View("Form", new ClinicPlanFormViewModel());

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var item = await plans.FindAsync(id, cancellationToken);
        if (item is null)
            return NotFound();

        return View("Form", new ClinicPlanFormViewModel
        {
            Id = item.Id, Version = item.Version, Name = item.Offer.Name,
            EnglishName = item.Offer.EnglishName, EnglishDescription = item.Offer.EnglishDescription,
            Description = item.Offer.Description, Price = item.Offer.Price.ToString("0.##", CultureInfo.InvariantCulture),
            Period = item.Offer.Period, GraceDays = item.GraceDays,
            Modules = Enum.GetValues<ClinicPlanModule>().Where(module => module != ClinicPlanModule.None && item.Offer.Modules.HasFlag(module)).ToArray()
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create(ClinicPlanFormViewModel model, CancellationToken cancellationToken)
    {
        if (model.Id.HasValue)
            return BadRequest();
        return await SaveAsync(model, cancellationToken);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(ClinicPlanFormViewModel model, CancellationToken cancellationToken)
    {
        if (!model.Id.HasValue || model.Version is not { Length: 8 })
            return BadRequest();
        return await SaveAsync(model, cancellationToken);
    }

    [HttpPost]
    public async Task<IActionResult> Visibility(int id, byte[]? version, bool isPublic, CancellationToken cancellationToken)
    {
        if (version is not { Length: 8 })
            return BadRequest();

        return Complete(await plans.SetVisibilityAsync(id, version, isPublic, cancellationToken));
    }

    private async Task<IActionResult> SaveAsync(ClinicPlanFormViewModel model, CancellationToken cancellationToken)
    {
        if (model.Modules.Any(module => module == ClinicPlanModule.None || !Enum.IsDefined(module)))
            ModelState.AddModelError(nameof(model.Modules), localization["ClinicPlanModulesRequired"]);
        if (!ModelState.IsValid)
            return View("Form", model);

        return Complete(await plans.SaveAsync(model.Id, model.Version, model.ToTerms(), cancellationToken));
    }

    private IActionResult Complete(ClinicPlanSaveResult result)
    {
        if (result == ClinicPlanSaveResult.NotFound)
            return NotFound();

        if (result == ClinicPlanSaveResult.Conflict)
            TempData["ErrorMessage"] = localization["WorkflowChanged"].Value;
        else
            TempData["Message"] = localization["SuccessMessage"].Value;

        return RedirectToAction(nameof(Index));
    }
}
