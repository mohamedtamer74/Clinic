using Clinic.Infrastructure.Filters;

namespace Clinic.Web.Controllers;

[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
public sealed class DeviceCatalogController(IServiceProvider serviceProvider, IStringLocalizer<ClinicDevice> localizer)
    : BaseAjaxController<ClinicDevice, DeviceViewModel, DeviceFormViewModel>(serviceProvider, localizer)
{
    [HttpGet]
    public override async Task<IActionResult> Index() => View(await _baseRepository.AsQueryable().AsNoTracking()
        .OrderBy(device => device.Name).ProjectToType<DeviceViewModel>().ToListAsync(HttpContext.RequestAborted));

    [Authorize(Roles = AppRoles.Admin)]
    public override Task<IActionResult> Create() => base.Create();

    [Authorize(Roles = AppRoles.Admin)]
    public override Task<IActionResult> Edit(int id) => base.Edit(id);

    [Authorize(Roles = AppRoles.Admin)]
    [ValidateModelState(ReturnBadRequest = false)]
    public override Task<IActionResult> Create(DeviceFormViewModel formView) => SaveAsync(formView, isEdit: false);

    [Authorize(Roles = AppRoles.Admin)]
    [ValidateModelState(ReturnBadRequest = false)]
    public override Task<IActionResult> Edit(DeviceFormViewModel formView) => SaveAsync(formView, isEdit: true);

    [NonAction]
    public override Task<IActionResult> Details(int id) => Task.FromResult<IActionResult>(NotFound());

    [NonAction]
    public override Task<IActionResult> Delete(int id) => Task.FromResult<IActionResult>(NotFound());

    [NonAction]
    public override Task<IActionResult> Restore(int id) => Task.FromResult<IActionResult>(NotFound());

    private async Task<IActionResult> SaveAsync(DeviceFormViewModel model, bool isEdit)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);
        if (isEdit && !model.Id.HasValue)
            return NotFound();

        var cancellationToken = HttpContext.RequestAborted;
        var name = model.Name.Trim();
        var editingId = isEdit ? model.Id : null;
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        if (await _baseRepository.AsQueryable(includeSoftDeleted: true).AnyAsync(
            device => device.Name == name && device.Id != editingId, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Name), _localization["DeviceNameTaken"]);
            return ValidationProblem(ModelState);
        }

        var device = isEdit
            ? await _baseRepository.AsQueryable().FirstOrDefaultAsync(device => device.Id == editingId, cancellationToken)
            : new ClinicDevice();
        if (device is null)
            return NotFound();
        if (isEdit && device.Version != model.Version)
            return Conflict(_localization["WorkflowChanged"].Value);

        device.Name = name;
        var userId = User.GetUserId();
        if (isEdit)
            device.SetLastUpdatedOn(userId);
        else
        {
            device.SetCreatedOn(userId);
            await _baseRepository.AddAsync(device);
        }

        await _unitOfWork.Complete();
        await transaction.CommitAsync(cancellationToken);
        return PartialView("_Row", device.Adapt<DeviceViewModel>());
    }
}
