using Clinic.Web.Extensions;
using Clinic.Application.Services;
using Clinic.Web.Middlewares;

namespace Clinic.Web.Controllers;

[Authorize(Roles = AppRoles.PlatformAdmin)]
public sealed class PlatformPortalController(IClinicOnboarding onboarding, IClinicPlanCatalog plans, ClinicPortalScope portal,
    IStringLocalizer<PlatformPortalController> localization) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int days = 30, CancellationToken cancellationToken = default)
    {
        days = days == 90 ? 90 : 30;
        ViewData["Days"] = days;
        return View(await onboarding.GetOverviewAsync(days, cancellationToken));
    }

    [HttpGet]
    public IActionResult Requests() => View();

    [HttpGet]
    public IActionResult Clinics() => View();

    [HttpPost]
    public async Task<IActionResult> RequestsList([FromForm] IFormCollection form, CancellationToken cancellationToken) =>
        await RenderPageAsync(await onboarding.ListRequestsAsync(TableQuery(form), cancellationToken), "_RequestsRow", form);

    [HttpPost]
    public async Task<IActionResult> ClinicsList([FromForm] IFormCollection form, CancellationToken cancellationToken) =>
        await RenderPageAsync(await onboarding.ListClinicsAsync(TableQuery(form), cancellationToken), "_ClinicsRow", form);

    private static PlatformTableQuery TableQuery(IFormCollection form)
    {
        var start = int.TryParse(form["start"], out var offset) ? Math.Max(0, offset) : 0;
        var take = int.TryParse(form["length"], out var length) && length > 0 ? Math.Min(100, length) : 25;
        var column = form["order[0][column]"].ToString();
        return new(start, take, form["search[value]"].ToString().Trim(), form[$"columns[{column}][name]"].ToString(),
            string.Equals(form["order[0][dir]"], "desc", StringComparison.OrdinalIgnoreCase), form["status"].ToString());
    }

    private async Task<IActionResult> RenderPageAsync<T>(PlatformPage<T> page, string partial, IFormCollection form)
    {
        var rows = new List<string>(page.Items.Count);
        foreach (var item in page.Items)
            rows.Add(await this.RenderPartialViewAsync(partial, item));
        return Json(new DataTablesResultViewModel
        {
            Draw = int.TryParse(form["draw"], out var draw) ? draw : 0,
            RecordsTotal = page.Total,
            RecordsFiltered = page.Filtered,
            Data = rows
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new ClinicCreationFormViewModel();
        await PopulatePlansAsync(model.Subscription, null, cancellationToken);
        return Form(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ClinicCreationFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await PopulatePlansAsync(model.Subscription, null, cancellationToken);
            return Form(model);
        }
        if (User.GetUserId() is not int actorId)
            return Forbid();

        var result = await onboarding.CreateAsync(model.ToApplicant(), model.Slug, actorId, model.Subscription.ToSelection(), cancellationToken);
        if (result.Error is null)
            return Invitation(result);

        ModelState.AddModelError(result.Error == "ClinicSubscriptionInvalid" ? "Subscription.RevisionId" : nameof(model.Slug), localization[result.Error]);
        await PopulatePlansAsync(model.Subscription, null, cancellationToken);
        return Form(model);
    }

    [HttpGet]
    public async Task<IActionResult> Approve(int id, CancellationToken cancellationToken)
    {
        var request = await onboarding.GetRequestAsync(id, cancellationToken);
        if (request is null || request.ApprovedSlug is not null)
            return NotFound();

        var model = new ClinicApprovalFormViewModel { RequestId = id, Request = request };
        model.Subscription.RevisionId = request.Plan?.Id;
        await PopulatePlansAsync(model.Subscription, request.Plan, cancellationToken);
        return Form(model);
    }

    [HttpPost]
    public async Task<IActionResult> Approve(ClinicApprovalFormViewModel model, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not int actorId)
            return Forbid();
        if (ModelState.IsValid)
        {
            var result = await onboarding.ApproveAsync(model.RequestId, model.Slug, actorId, model.Subscription.ToSelection(), cancellationToken);
            if (result.Error is null)
                return Invitation(result);
            if (result.Error is "ClinicRequestNotPending" or "WorkflowChanged")
                return ReturnToDashboard(result.Error);

            ModelState.AddModelError(result.Error == "ClinicSubscriptionInvalid" ? "Subscription.RevisionId" : nameof(model.Slug), localization[result.Error]);
        }

        model.Request = await onboarding.GetRequestAsync(model.RequestId, cancellationToken);
        await PopulatePlansAsync(model.Subscription, model.Request?.Plan, cancellationToken);
        return model.Request is null ? NotFound() : Form(model);
    }

    [HttpGet]
    public async Task<IActionResult> AssignSubscription(int id, CancellationToken cancellationToken)
    {
        var model = new ClinicSubscriptionFormViewModel();
        await PopulatePlansAsync(model, null, cancellationToken);
        ViewData["ClinicId"] = id;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> AssignSubscription(int id, ClinicSubscriptionFormViewModel model, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not int actorId)
            return Forbid();
        if (ModelState.IsValid)
        {
            var error = await onboarding.AssignSubscriptionAsync(id, actorId, model.ToSelection(), cancellationToken);
            if (error is null)
                return RedirectToAction(nameof(Clinics));
            ModelState.AddModelError(string.Empty, localization[error]);
        }
        await PopulatePlansAsync(model, null, cancellationToken);
        ViewData["ClinicId"] = id;
        return View(model);
    }

    private async Task PopulatePlansAsync(ClinicSubscriptionFormViewModel model, ClinicRequestedPlan? requested,
        CancellationToken cancellationToken)
    {
        var options = (await plans.GetAllAsync(cancellationToken)).Select(plan => new SelectListItem(
            $"{plan.Offer.Name} · {plan.Offer.Price:0.##} · {localization[$"ClinicPlan{plan.Offer.Period}"]}",
            plan.Offer.RevisionId.ToString())).ToList();
        if (requested is not null && options.All(option => option.Value != requested.Id.ToString()))
            options.Insert(0, new SelectListItem($"{requested.Name} · {requested.Price:0.##} · {localization[$"ClinicPlan{requested.Period}"]}",
                requested.Id.ToString()));
        model.Plans = options;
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
