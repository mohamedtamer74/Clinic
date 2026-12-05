using Clinic.Controllers.Common;
using Clinic.Web.Extensions;
using Clinic.Web.Helpers;
using Clinic.Web.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace Clinic.Web.Controllers;

[Authorize]
public class AppointmentsController : BaseController<Appointment, AppointmentViewModel, AppointmentFormViewModel>
{
    private readonly IAppointmentService _appointmentService;
    private readonly IBaseRepository<DoctorSchedule> _scheduleRepository;
    private readonly IDoctorService _doctorService;
    private readonly IBaseRepository<Appointment> _appointmentRepository;
    private readonly IHubContext<AppointmentHub> _hubContext;
    private readonly IClinicBookingConfiguration _bookingConfiguration;
    private readonly IInvoiceService _invoiceService;
    private readonly IClinicSubscriptionAccess _subscription;

    public AppointmentsController(IServiceProvider _serviceProvider, IStringLocalizer<Appointment> localization, IAppointmentService appointmentService, IBaseRepository<DoctorSchedule> scheduleRepository, IBaseRepository<Appointment> appointmentRepository, IDoctorService doctorService, IHubContext<AppointmentHub> hubContext, IClinicBookingConfiguration bookingConfiguration,
        IInvoiceService invoiceService, IClinicSubscriptionAccess subscription) : base(_serviceProvider, localization)
    {
        _appointmentService = appointmentService;
        _scheduleRepository = scheduleRepository;
        _appointmentRepository = appointmentRepository;
        _doctorService = doctorService;
        _hubContext = hubContext;
        _bookingConfiguration = bookingConfiguration;
        _invoiceService = invoiceService;
        _subscription = subscription;
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> CheckIn(int id, CancellationToken cancellationToken)
    {
        if (await _subscription.GetAsync(ClinicPlanModule.Billing, cancellationToken) != ClinicModuleAccess.None)
            return BadRequest(_localization["InvalidInvoice"].Value);

        var result = await _invoiceService.CheckInWithoutInvoiceAsync(id, User.GetUserId(), cancellationToken);
        return result.Success ? Ok() : BadRequest(_localization[result.Error!].Value);
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> GetAvailableDays(int doctorId, int? appointmentId, CancellationToken cancellationToken)
    {
        var days = await _appointmentService.GetAvailableDaysAsync(doctorId, cancellationToken, appointmentId);
        return Json(days);
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> GetAvailableTimes(int doctorId, DateOnly date, int? appointmentId, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        return Json(await _appointmentService.GetAvailableTimesAsync(doctorId, date, appointmentId, cancellationToken));
    }

    public override async Task<IActionResult> Index()
    {
        ViewBag.TodayBookingMode = await _bookingConfiguration.GetModeAsync(HttpContext.RequestAborted);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> List([FromForm] IFormCollection form)
    {
        var filters = form.GetFilters();

        var userId = User.GetUserId();

        var doctorId = await _doctorService.GetDoctorIdByUserIdAsync(userId ?? 0, cancellationToken: HttpContext.RequestAborted);
        
        // Get new filter parameters
        var isTodayOnly = form["isTodayOnly"].FirstOrDefault()?.ToLower() == "true";
        var filterDoctorId = int.TryParse(form["filterDoctorId"], out var fdId) ? fdId : (int?)null;
        var filterStatus = int.TryParse(form["filterStatus"], out var fsId) ? fsId : (int?)null;
        DateTime? fromDate = DateTime.TryParse(form["filterFromDate"], out var fDate) ? fDate : (DateTime?)null;
        DateTime? toDate = DateTime.TryParse(form["filterToDate"], out var tDate) ? tDate : (DateTime?)null;

        var affectedByDoctorLeave = (User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Assistant)) &&
            bool.TryParse(form["affectedByDoctorLeave"], out var affected) && affected;
        var result = await _appointmentService.GetPagedAsync(filters, doctorId, isTodayOnly, filterDoctorId, filterStatus, fromDate, toDate, affectedByDoctorLeave, cancellationToken: HttpContext.RequestAborted);

        var rows = new List<string>();
        foreach (var appointment in result.Items)
            rows.Add(await this.RenderPartialViewAsync(viewName: "_Row", model: appointment));

        return Json(new DataTablesResultViewModel
        {
            Draw = int.Parse(form["draw"]!),
            RecordsTotal = result.TotalCount,
            RecordsFiltered = result.FilteredCount,
            Data = rows
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetDoctorsForFilter()
    {
        var doctors = await _appointmentService.GetDoctorsSelectListAsync(cancellationToken: HttpContext.RequestAborted);
        return Json(doctors);
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> SearchByPhone(string phoneNumber)
    {
        var result = await _appointmentService.SearchByPhoneAsync(phoneNumber, cancellationToken: HttpContext.RequestAborted);
        return Json(result);
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public IActionResult SearchPhoneModal()
    {
        return PartialView("_SearchPhoneModal");
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public override async Task<IActionResult> Create()
    {

        var patientId = Request.Query["patientId"].ToIntOrNull();
        var contactId = Request.Query["contactId"].ToIntOrNull();

        var viewModel = await _appointmentService.GetCreateViewModelAsync(patientId ?? 0, contactId ?? 0, cancellationToken: HttpContext.RequestAborted);
        if (viewModel is null)
            return NotFound();

        return View("Form", viewModel);
    }

    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public override async Task<IActionResult> Create(AppointmentFormViewModel viewModel)
    {
        if (!ModelState.IsValid)
        {
            await _appointmentService.PopulateFormSelectListsAsync(viewModel, cancellationToken: HttpContext.RequestAborted);
            return View("Form", viewModel);
        }

        var success = await _appointmentService.CreateAppointmentAsync(viewModel, User.GetUserId(), ModelState);
        if (!success)
        {
            return View("Form", viewModel);
        }

        // نبعت إشعار SignalR للدكتور لو الحجز لنفس اليوم
        if (viewModel.AppointmentDate.Date == ClinicBookingCalendar.Now.Date)
        {
            await _hubContext.Clients.Group($"doctor-{viewModel.DoctorId}").SendAsync("RefreshQueue");
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> Cancel(int id)
    {
        var (success, errorMessage, doctorId) = await _appointmentService.CancelAppointmentAsync(id, User.GetUserId());

        if (!success)
            return BadRequest(errorMessage ?? _localization[DisplayNames.CannotCancel].Value);

        if (doctorId > 0)
        {
            await _hubContext.Clients.Group($"doctor-{doctorId}").SendAsync("RefreshQueue");
        }

        return Json(new { success = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<IActionResult> MarkAsNoShow(int id)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var appointment = await _baseRepository.GetAsync(a => a.Id == id);

        if (appointment is null)
            return NotFound();

        var doctorId = await _doctorService.GetDoctorIdByUserIdAsync(User.GetUserId() ?? 0, cancellationToken: HttpContext.RequestAborted);
        if (appointment.DoctorId != doctorId)
            return Forbid();
        if (appointment.Status != AppointmentStatus.Booked || appointment.CheckInTime.HasValue ||
            appointment.AppointmentDate.Date != ClinicBookingCalendar.Now.Date)
            return BadRequest();

        var leaveDate = DateOnly.FromDateTime(appointment.AppointmentDate);
        if (await _unitOfWork.Repository<DoctorLeave>().AsQueryable()
            .AnyAsync(leave => leave.DoctorId == appointment.DoctorId && leave.Date == leaveDate))
            return BadRequest(_localization["DoctorOnLeave"].Value);

        appointment.Status = AppointmentStatus.NoShow;

        _baseRepository.Update(appointment);
        await _unitOfWork.Complete();
        await transaction.CommitAsync();

        await _hubContext.Clients.Group($"doctor-{appointment.DoctorId}").SendAsync("RefreshQueue");

        return Json(new { success = true });
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<IActionResult> Queue()
    {
        var userId = User.GetUserId();
        var doctorId = await _doctorService.GetDoctorIdByUserIdAsync(userId ?? 0, cancellationToken: HttpContext.RequestAborted);
        ViewBag.DoctorId = doctorId ?? 0;
        var queue = await _appointmentService.GetQueueForDoctorAsync(doctorId ?? 0, cancellationToken: HttpContext.RequestAborted);
        return View(queue);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<IActionResult> CallNext()
    {
        var userId = User.GetUserId();
        var doctorId = await _doctorService.GetDoctorIdByUserIdAsync(userId ?? 0, cancellationToken: HttpContext.RequestAborted);
        var next = await _appointmentService.CallNextPatientAsync(doctorId ?? 0, User.GetUserId());

        if (doctorId.HasValue)
        {
            await _hubContext.Clients.Group($"doctor-{doctorId.Value}").SendAsync("RefreshQueue");
        }

        return Json(new { success = next != null, appointmentId = next?.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<IActionResult> Skip(int id)
    {
        var appointment = await _baseRepository.GetAsync(a => a.Id == id);
        var doctorId = await _doctorService.GetDoctorIdByUserIdAsync(User.GetUserId() ?? 0, cancellationToken: HttpContext.RequestAborted);
        if (appointment == null || appointment.DoctorId != doctorId)
            return Forbid();
        var success = await _appointmentService.SkipPatientAsync(id, User.GetUserId());

        if (appointment is not null)
        {
            await _hubContext.Clients.Group($"doctor-{appointment.DoctorId}").SendAsync("RefreshQueue");
        }

        return success ? Json(new { success }) : BadRequest(_localization["WorkflowChanged"].Value);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<IActionResult> Resume(int id)
    {
        var doctorId = await _doctorService.GetDoctorIdByUserIdAsync(User.GetUserId() ?? 0, cancellationToken: HttpContext.RequestAborted);
        if (!doctorId.HasValue || !await _appointmentService.ResumePatientAsync(id, doctorId.Value, User.GetUserId()))
            return BadRequest(_localization["FinishCurrentPatient"].Value);
        await _hubContext.Clients.Group($"doctor-{doctorId}").SendAsync("RefreshQueue");
        return Json(new { success = true, appointmentId = id });
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> Reschedule(int id)
    {
        var model = await _appointmentService.GetRescheduleViewModelAsync(id, cancellationToken: HttpContext.RequestAborted);
        return model == null ? BadRequest(_localization["CannotReschedule"].Value) : View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> Reschedule(AppointmentFormViewModel model)
    {
        var oldDoctorId = await _appointmentRepository.AsQueryable().Where(a => a.Id == model.Id)
            .Select(a => a.DoctorId).FirstOrDefaultAsync();
        if (!ModelState.IsValid)
        {
            await _appointmentService.PopulateFormSelectListsAsync(model, cancellationToken: HttpContext.RequestAborted);
            return View("Form", model);
        }
        if (!await _appointmentService.RescheduleAppointmentAsync(model, User.GetUserId(), ModelState))
            return View("Form", model);
        await _hubContext.Clients.Group($"doctor-{oldDoctorId}").SendAsync("RefreshQueue");
        if (model.DoctorId != oldDoctorId)
            await _hubContext.Clients.Group($"doctor-{model.DoctorId}").SendAsync("RefreshQueue");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [NonAction]
    public override Task<IActionResult> Edit(int id) => Task.FromResult<IActionResult>(BadRequest());
    [NonAction]
    public override Task<IActionResult> Edit(AppointmentFormViewModel model) => Task.FromResult<IActionResult>(BadRequest());
    [NonAction]
    public override Task<IActionResult> Delete(int id) => Task.FromResult<IActionResult>(BadRequest());
    [NonAction]
    public override Task<IActionResult> Restore(int id) => Task.FromResult<IActionResult>(BadRequest());

    [HttpGet]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<IActionResult> GetQueue()
    {
        var userId = User.GetUserId();
        var doctorId = await _doctorService.GetDoctorIdByUserIdAsync(userId ?? 0, cancellationToken: HttpContext.RequestAborted);
        var queue = await _appointmentService.GetQueueForDoctorAsync(doctorId ?? 0, cancellationToken: HttpContext.RequestAborted);
        foreach (var appointment in queue)
            appointment.BookingReference = AppointmentDisplay.BookingReference(appointment.BookingMode,
                appointment.AppointmentDate, appointment.QueueNumber, prefixQueueNumber: true);
        return Json(queue);
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public override async Task<IActionResult> Details(int id)
    {
        var viewModel = await _appointmentService.GetAppointmentDetailsAsync(id, cancellationToken: HttpContext.RequestAborted);
        if (viewModel is null)
            return NotFound();

        return View(viewModel);
    }
}
