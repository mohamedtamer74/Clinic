namespace Clinic.Controllers.Common;
using Clinic.Application.ExtensionMethods;
using Clinic.Application.Services;

[Authorize]
public class BaseController<T, TView, TFormView> : Controller
   where T : EntityBase, IEntity
   where TView : class, IEntityDto
   where TFormView : class, IEntityDto
{
    protected IBaseRepository<T> _baseRepository;
    protected IUnitOfWork _unitOfWork;
    public readonly IStringLocalizer _localization;
    protected readonly ICurrentUserService _currentUserService;

    public BaseController(IServiceProvider _serviceProvider, IStringLocalizer<T> localization)
    {
        _unitOfWork = _serviceProvider.GetRequiredService<IUnitOfWork>();
        _baseRepository = _unitOfWork.Repository<T>();
        _localization = localization;
        _currentUserService = _serviceProvider.GetRequiredService<ICurrentUserService>();
    }

    public virtual async Task<IActionResult> Index()
    {
        var data = await _baseRepository
                 .AsQueryable(includeSoftDeleted: _currentUserService.IsAdmin).AsNoTracking()
                 .ProjectToType<TView>()
                 .ToListAsync(HttpContext.RequestAborted);

        return View(data);
    }

    [HttpGet]
    public virtual async Task<IActionResult> Create()
    {
        var formView = Activator.CreateInstance<TFormView>();
        return View(AppFormsName.Form, formView);
    }
    [HttpPost]
    public virtual async Task<IActionResult> Create(TFormView formView)
    {
        if (!ModelState.IsValid)
            return View(AppFormsName.Form, formView);

        var entity = formView.Adapt<T>();
        await _baseRepository.AddAsync(entity);
        await _unitOfWork.Complete();

        return RedirectToAction(nameof(Index));
    }

    public virtual async Task<IActionResult> Edit(int id)
    {
        var data = await _baseRepository.AsQueryable().AsNoTracking()
               .Where(x => x.Id == id)
               .ProjectToType<TFormView>()
               .FirstOrDefaultAsync(HttpContext.RequestAborted);

        if (data == null)
            return NotFound();

        return View(AppFormsName.Form, data);
    }
    [HttpPost]
    public virtual async Task<IActionResult> Edit(TFormView formView)
    {
        if (!ModelState.IsValid)
            return View(AppFormsName.Form, formView);

        var data = await _baseRepository.AsQueryable()
            .Where(x => x.Id == formView.Id)
            .FirstOrDefaultAsync();

        if (data is null)
            return NotFound();

        formView.Adapt(data);
        await _unitOfWork.Complete();

        return RedirectToAction(nameof(Index));
    }

    public virtual async Task<IActionResult> Delete(int id)
    {
        var project = await _baseRepository.GetAsync(a => a.Id == id);
        if (project is null)
            return NotFound();

        _baseRepository.Delete(project);
        await _unitOfWork.Complete();

        //TempData["Message"] = "تم الحذف بنجاح";
        return Ok();
    }
    public virtual async Task<IActionResult> Details(int id)
    {
        var data = await _baseRepository.AsQueryable().AsNoTracking()
              .Where(x => x.Id == id)
              .ProjectToType<TView>()
              .FirstOrDefaultAsync(HttpContext.RequestAborted);

        if (data == null)
            return NotFound();

        return View(AppFormsName.Details, data);
    }

    [HttpPost]
    public virtual async Task<IActionResult> Restore(int id)
    {
        var result = await _baseRepository
            .AsQueryable(includeSoftDeleted: true)
            .RestoreAsync(id, User.GetUserId() ?? 0);

        if (result <= 0)
            return BadRequest();

        var view = await _baseRepository
            .AsQueryable()
            .Where(x => x.Id == id)
            .ProjectToType<TView>()
            .FirstOrDefaultAsync();

        if (view is null)
            return NotFound();

        return PartialView("_Row", view);
    }
}
