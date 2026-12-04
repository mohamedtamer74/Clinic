using Clinic.Application.ExtensionMethods;
using Clinic.Application.Services;
using Clinic.Infrastructure.Filters;

namespace Clinic.Web.Controllers.Common;

[Authorize]
public class BaseAjaxController<T, TView, TFormView> : Controller
  where T : EntityBase, IEntity
  where TView : class, IEntityDto
  where TFormView : class, IEntityDto
{
    protected IBaseRepository<T> _baseRepository;
    protected IUnitOfWork _unitOfWork;
    public readonly IStringLocalizer _localization;
    protected readonly ICurrentUserService _currentUserService;
    
    public BaseAjaxController(IServiceProvider _serviceProvider, IStringLocalizer<T> localization)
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


    [HttpGet, ValidateAjaxOnly]
    public virtual async Task<IActionResult> Create()
    {
        var formView = Activator.CreateInstance<TFormView>();
        return PartialView("_Form", formView);
    }
    [HttpPost, ValidateModelState]
    public virtual async Task<IActionResult> Create(TFormView formView)
    {
        var entity = formView.Adapt<T>();
        entity.SetCreatedOn(User.GetUserId());
        await _baseRepository.AddAsync(entity);
        await _unitOfWork.Complete();

        var view = await _baseRepository
            .AsQueryable()
            .ProjectToType<TView>()
            .FirstOrDefaultAsync(x => x.Id == entity.Id);

        return PartialView("_Row", view);
    }


    [HttpGet, ValidateAjaxOnly]
    public virtual async Task<IActionResult> Edit(int id)
    {
        var data = await _baseRepository.AsQueryable().AsNoTracking()
              .Where(x => x.Id == id)
              .ProjectToType<TFormView>()
              .FirstOrDefaultAsync(HttpContext.RequestAborted);

        if (data == null)
            return NotFound();

        return PartialView("_Form", data);
    }
    [HttpPost, ValidateModelState]
    public virtual async Task<IActionResult> Edit(TFormView formView)
    {
        var data = await _baseRepository.AsQueryable()
            .FirstOrDefaultAsync(x => x.Id == formView.Id);

        if (data is null)
            return NotFound();

        formView.Adapt(data);
        data.SetLastUpdatedOn(User.GetUserId());
        await _unitOfWork.Complete();

        var view = await _baseRepository
             .AsQueryable()
             .ProjectToType<TView>()
             .FirstOrDefaultAsync(x => x.Id == formView.Id);

        return PartialView("_Row", view);

    }


    [HttpGet, ValidateAjaxOnly]
    public virtual async Task<IActionResult> Details(int id)
    {

        var data = await _baseRepository.AsQueryable().AsNoTracking()
              .Where(x => x.Id == id)
              .ProjectToType<TView>()
              .FirstOrDefaultAsync(HttpContext.RequestAborted);

        if (data == null)
            return NotFound();

        return PartialView("_Details", data);
    }
    [HttpPost]
    public virtual async Task<IActionResult> Delete(int id)
    {
        var entity = await _baseRepository.GetAsync(a => a.Id == id);

        if (entity is null)
            return NotFound(_localization[Errors.NotFound]);

        _baseRepository.Delete(entity);

        var result = await _unitOfWork.Complete();

        if (result <= 0)
            return BadRequest();

        var view = await _baseRepository
            .AsQueryable(includeSoftDeleted: true)
            .Where(x => x.Id == id)
            .ProjectToType<TView>()
            .FirstOrDefaultAsync();

        if (view is null)
            return NotFound();

        return PartialView("_Row", view);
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
