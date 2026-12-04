using Clinic.Application.Services;
using Clinic.Infrastructure.Filters;

namespace Clinic.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class DoctorsController : BaseAjaxController<Doctor, DoctorViewModel, DoctorFormViewModel>
{
    private readonly IDoctorService _doctorService;

    public DoctorsController(
        IServiceProvider serviceProvider,
        IStringLocalizer<Doctor> localization,
        IDoctorService doctorService)
        : base(serviceProvider, localization)
    {
        _doctorService = doctorService;
    }

    public override async Task<IActionResult> Index()
    {
        var data = await _baseRepository.AsQueryable(true).AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .ProjectToType<DoctorViewModel>()
            .ToListAsync(HttpContext.RequestAborted);

        return View(data);
    }

    public new async Task<IActionResult> Create()
    {
        var viewModel = new DoctorFormViewModel
        {
            Specialties = await _doctorService.GetSpecialtiesSelectListAsync(cancellationToken: HttpContext.RequestAborted)
        };

        return View("Form", viewModel);
    }

    [ValidateModelState(ReturnBadRequest = false)]
    public override async Task<IActionResult> Create(DoctorFormViewModel viewModel)
    {
        var success = await _doctorService.CreateDoctorAsync(viewModel, User.GetUserId(), ModelState);
        if (!success)
            return View("Form", viewModel);

        return RedirectToAction(nameof(Index));
    }

    public new async Task<IActionResult> Edit(int id)
    {
        var doctor = await _baseRepository.AsQueryable().AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .Include(d => d.Schedules)
            .FirstOrDefaultAsync(d => d.Id == id, HttpContext.RequestAborted);

        if (doctor is null)
            return NotFound();

        var viewModel = doctor.Adapt<DoctorFormViewModel>();
        viewModel.Specialties = await _doctorService.GetSpecialtiesSelectListAsync(cancellationToken: HttpContext.RequestAborted);

        return View("Form", viewModel);
    }

    [ValidateModelState(ReturnBadRequest = false)]
    public override async Task<IActionResult> Edit(DoctorFormViewModel viewModel)
    {
        var result = await _doctorService.EditDoctorAsync(viewModel, User.GetUserId(), ModelState);
        if (result is null)
            return NotFound();

        if (result == false)
            return View("Form", viewModel);

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Calendar(int id, DateOnly? week, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        var date = week ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var weekStart = date.AddDays(-((int)date.DayOfWeek + 6) % 7);
        if (weekStart.DayNumber > DateOnly.MaxValue.DayNumber - 6)
            return BadRequest();

        var calendar = await _doctorService.GetCalendarAsync(id, weekStart, cancellationToken);
        return calendar is null ? NotFound() : View(calendar);
    }

    [HttpGet]
    public async Task<IActionResult> SchedulesPartial(int id)
    {
        var vm = await _doctorService.GetSchedulesViewModelAsync(id, cancellationToken: HttpContext.RequestAborted);
        return PartialView("_SchedulesOffcanvas", vm);
    }

    [HttpGet]
    public async Task<IActionResult> LeavesPartial(int id)
    {
        var viewModel = await _doctorService.GetLeavesViewModelAsync(id, cancellationToken: HttpContext.RequestAborted);
        if (viewModel is null)
            return NotFound();

        return PartialView("_LeavesOffcanvas", viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSchedule([FromForm] AddScheduleRequest request)
    {
        var (success, message) = await _doctorService.AddScheduleAsync(request, User.GetUserId());
        return Json(new { success, message });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSchedule(int id)
    {
        var (success, message) = await _doctorService.DeleteScheduleAsync(id);
        return Json(new { success, message });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddLeave([FromForm] DoctorLeaveFormViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return Json(new { success = false, message = _localization["InvalidDoctorLeaveDate"].Value });

        var (success, message) = await _doctorService.AddLeaveAsync(viewModel, User.GetUserId());
        return Json(new { success, message });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLeave(int id)
    {
        var (success, message) = await _doctorService.DeleteLeaveAsync(id);
        return Json(new { success, message });
    }

    [HttpGet]
    public async Task<IActionResult> DetailsPartial(int id)
    {
        var viewModel = await _doctorService.GetDoctorDetailsAsync(id, cancellationToken: HttpContext.RequestAborted);
        if (viewModel is null)
            return NotFound();

        return PartialView("_DetailsOffcanvas", viewModel);
    }

    [HttpPost]
    public override async Task<IActionResult> Delete(int id)
    {
        var view = await _doctorService.DeleteDoctorAsync(id, User.GetUserId());
        if (view is null)
            return NotFound(_localization[Errors.NotFound]);

        return PartialView("_Row", view);
    }

    [HttpPost]
    public override async Task<IActionResult> Restore(int id)
    {
        var view = await _doctorService.RestoreDoctorAsync(id, User.GetUserId());
        if (view is null)
            return NotFound();

        return PartialView("_Row", view);
    }
}
