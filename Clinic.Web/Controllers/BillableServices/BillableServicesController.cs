using Clinic.Infrastructure.Filters;

namespace Clinic.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public sealed class BillableServicesController(IServiceProvider serviceProvider, IStringLocalizer<BillableService> localizer)
    : BaseAjaxController<BillableService, BillableServiceViewModel, BillableServiceFormViewModel>(serviceProvider, localizer)
{
    [HttpGet]
    public override async Task<IActionResult> Index() => View(await _baseRepository.AsQueryable().AsNoTracking()
        .OrderBy(service => service.Name).ProjectToType<BillableServiceViewModel>().ToListAsync(HttpContext.RequestAborted));

    [ValidateModelState(ReturnBadRequest = false)]
    public override Task<IActionResult> Create(BillableServiceFormViewModel formView) => SaveAsync(formView, isEdit: false);

    [ValidateModelState(ReturnBadRequest = false)]
    public override Task<IActionResult> Edit(BillableServiceFormViewModel formView) => SaveAsync(formView, isEdit: true);

    [NonAction]
    public override Task<IActionResult> Details(int id) => Task.FromResult<IActionResult>(NotFound());

    [NonAction]
    public override Task<IActionResult> Delete(int id) => Task.FromResult<IActionResult>(NotFound());

    [NonAction]
    public override Task<IActionResult> Restore(int id) => Task.FromResult<IActionResult>(NotFound());

    private async Task<IActionResult> SaveAsync(BillableServiceFormViewModel model, bool isEdit)
    {
        if (model.UnitPrice is { } price && decimal.Round(price, 2) != price)
            ModelState.AddModelError(nameof(model.UnitPrice), _localization[Errors.InvalidPrice]);
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);
        if (isEdit && !model.Id.HasValue)
            return NotFound();

        var cancellationToken = HttpContext.RequestAborted;
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var name = model.Name.Trim();
        var editingId = isEdit ? model.Id : null;
        if (await _baseRepository.AsQueryable(includeSoftDeleted: true).AnyAsync(service =>
            service.Name == name && service.Id != editingId, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Name), _localization["BillableServiceNameTaken"]);
            return ValidationProblem(ModelState);
        }

        var service = isEdit
            ? await _baseRepository.AsQueryable().FirstOrDefaultAsync(service => service.Id == model.Id, cancellationToken)
            : new BillableService();
        if (service is null)
            return NotFound();
        if (isEdit && service.Version != model.Version)
            return Conflict(_localization["WorkflowChanged"].Value);

        service.Name = name;
        service.UnitPrice = model.UnitPrice!.Value;
        if (isEdit)
            service.SetLastUpdatedOn(User.GetUserId());
        else
        {
            service.SetCreatedOn(User.GetUserId());
            await _baseRepository.AddAsync(service);
        }
        await _unitOfWork.Complete();
        await transaction.CommitAsync(cancellationToken);
        return PartialView("_Row", service.Adapt<BillableServiceViewModel>());
    }
}
