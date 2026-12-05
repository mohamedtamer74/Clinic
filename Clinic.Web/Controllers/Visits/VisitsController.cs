using Clinic.Controllers.Common;
using Clinic.Web.Extensions;
using Clinic.Web.Hubs;
using Clinic.Web.Middlewares;
using Microsoft.AspNetCore.SignalR;

namespace Clinic.Web.Controllers;

[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant},{AppRoles.Doctor}")]
public class VisitsController : BaseController<Visit, VisitViewModel, VisitFormViewModel>
{
    private readonly IBaseRepository<Appointment> _appointmentsRepository;
    private readonly IBaseRepository<Doctor> _doctorsRepository;
    private readonly IVisitService _visitService;
    private readonly IDoctorService _doctorService;
    private readonly IHubContext<AppointmentHub> _hubContext;
    private readonly ClinicPortalScope _portal;
    private readonly IClinicSubscriptionAccess _subscription;

    public VisitsController(
        IServiceProvider serviceProvider,
        IStringLocalizer<Visit> localization,
        IBaseRepository<Appointment> appointmentsRepository,
        IBaseRepository<Doctor> doctorsRepository,
        IVisitService visitService,
        IDoctorService doctorService,
        IHubContext<AppointmentHub> hubContext, ClinicPortalScope portal,
        IClinicSubscriptionAccess subscription) : base(serviceProvider, localization)
    {
        _appointmentsRepository = appointmentsRepository;
        _doctorsRepository = doctorsRepository;
        _visitService = visitService;
        _doctorService = doctorService;
        _hubContext = hubContext;
        _portal = portal;
        _subscription = subscription;
    }

    [HttpGet]
    public override Task<IActionResult> Index() => Task.FromResult<IActionResult>(View());

    [HttpGet]
    public async Task<IActionResult> GetDoctorsForFilter()
    {
        var doctors = await _doctorService.GetDoctorsSelectListAsync(cancellationToken: HttpContext.RequestAborted);
        return Json(doctors);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> List([FromForm] IFormCollection form)
    {
        var filters = form.GetFilters();

        int? doctorId = null;
        if (User.IsInRole(AppRoles.Doctor))
        {
            var userId = User.GetUserId();
            doctorId = await _doctorService.GetDoctorIdByUserIdAsync(userId ?? 0, cancellationToken: HttpContext.RequestAborted);
            if (!doctorId.HasValue)
                return Forbid();
        }

        var isTodayOnly = form["isTodayOnly"].FirstOrDefault()?.ToLower() == "true";
        var filterDoctorId = int.TryParse(form["filterDoctorId"], out var fdId) ? fdId : (int?)null;

        DateTime? fromDate = DateTime.TryParse(form["filterFromDate"], out var fd) ? fd : (DateTime?)null;
        DateTime? toDate   = DateTime.TryParse(form["filterToDate"],   out var td) ? td : (DateTime?)null;

        var result = await _visitService.GetPagedAsync(filters, doctorId, isTodayOnly, filterDoctorId, fromDate, toDate, cancellationToken: HttpContext.RequestAborted);

        var rows = new List<string>();
        foreach (var visit in result.Items)
            rows.Add(await this.RenderPartialViewAsync("_Row", visit));

        return Json(new DataTablesResultViewModel
        {
            Draw            = int.Parse(form["draw"]!),
            RecordsTotal    = result.TotalCount,
            RecordsFiltered = result.FilteredCount,
            Data            = rows
        });
    }

    [HttpGet]
    public override async Task<IActionResult> Details(int id)
    {
        var viewModel = await _visitService.GetVisitDetailsAsync(id, cancellationToken: HttpContext.RequestAborted);
        if (viewModel is null)
            return NotFound();

        if (!User.IsInRole(AppRoles.Admin) && !User.IsInRole(AppRoles.Assistant))
        {
            var doctorId = await _doctorService.GetDoctorIdByUserIdAsync(User.GetUserId() ?? 0, HttpContext.RequestAborted);
            if (doctorId != viewModel.DoctorId)
                return Forbid();
        }
        return View(viewModel);
    }

    // ─── Doctor-only: Checkup ────────────────────────────────────────────────

    [HttpGet]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<IActionResult> Checkup(int appointmentId)
    {
        var appointment = await _appointmentsRepository.AsQueryable()
            .Include(a => a.Doctor)
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment == null)
            return NotFound();

        var doctorId = await _doctorService.GetDoctorIdByUserIdAsync(User.GetUserId() ?? 0, cancellationToken: HttpContext.RequestAborted);
        if (appointment.DoctorId != doctorId)
            return Forbid();
        if (appointment.AppointmentDate.Date != ClinicBookingCalendar.Now.Date || appointment.Status != AppointmentStatus.InProgress)
            return RedirectToAction("Queue", "Appointments");

        var viewModel = new VisitFormViewModel
        {
            DoctorId    = appointment.DoctorId,
            PatientId   = appointment.PatientId,
            PatientName = appointment.Patient.Name,
            Age         = appointment.Patient.Age,
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<IActionResult> Checkup(VisitFormViewModel viewModel, int appointmentId, bool bookDevice = false)
    {
        if (bookDevice && _portal.Enabled)
            return NotFound();

        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var appointment = await _appointmentsRepository.AsQueryable()
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .Include(a => a.Invoice)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment == null)
        {
            ModelState.AddModelError(string.Empty, _localization[Errors.NotFound]);
            return View(viewModel);
        }

        var currentDoctorId = await _doctorService.GetDoctorIdByUserIdAsync(User.GetUserId() ?? 0, cancellationToken: HttpContext.RequestAborted);
        if (appointment.DoctorId != currentDoctorId)
            return Forbid();
        viewModel.PatientName = appointment.Patient.Name;
        viewModel.Age = appointment.Patient.Age;
        if (!ModelState.IsValid)
            return View(viewModel);

        if (appointment.Status != AppointmentStatus.InProgress || appointment.VisitId.HasValue ||
            appointment.AppointmentDate.Date != ClinicBookingCalendar.Now.Date)
        {
            ModelState.AddModelError(string.Empty, _localization[Errors.MustBeInProgress]);
            return View(viewModel);
        }

        var doctor = await _doctorsRepository.AsQueryable()
            .FirstOrDefaultAsync(d => d.Id == appointment.DoctorId);

        if (doctor == null)
        {
            ModelState.AddModelError(string.Empty, _localization[Errors.NotFound]);
            return View(viewModel);
        }

        if (appointment.DoctorId != doctor.Id)
        {
            ModelState.AddModelError(string.Empty, _localization[Errors.NotAuthorize]);
            return View(viewModel);
        }

        if (await _subscription.GetAsync(ClinicPlanModule.Billing, HttpContext.RequestAborted) == ClinicModuleAccess.Full)
        {
            if (appointment.Invoice == null)
                return BadRequest(_localization["InvalidInvoice"].Value);
            var discount = viewModel.Discount ?? appointment.Invoice.Discount ?? 0m;
            if (discount < 0 || discount > appointment.Invoice.TotalAmount || decimal.Round(discount, 2) != discount)
            {
                ModelState.AddModelError(nameof(viewModel.Discount), _localization["InvalidDiscount"]);
                return View(viewModel);
            }
            if (appointment.Invoice.CashHeld < appointment.Invoice.TotalAmount - discount)
            {
                ModelState.AddModelError(nameof(viewModel.Discount), _localization["InvoiceNotFullyPaid"]);
                return View(viewModel);
            }
            appointment.Invoice.ApplyDiscount(discount, User.GetUserId());
        }

        var visit = new Visit
        {
            Diagnosis     = viewModel.Diagnosis,
            Notes         = viewModel.Notes,
            DoctorId      = doctor.Id,
            PatientId     = appointment.PatientId,
            VisitDate     = DateTime.UtcNow,
            FollowUp      = new FollowUp { AllowedDays = viewModel.AllowedDays ?? 0 },
            AppointmentId = appointment.Id,
        };

        await _baseRepository.AddAsync(visit);
        appointment.Visit = visit;
        visit.SetCreatedOn(User.GetUserId());
        appointment.Status = AppointmentStatus.Completed;
        await _unitOfWork.Complete();
        appointment.VisitId = visit.Id;
        await _unitOfWork.Complete();
        await transaction.CommitAsync();
        await _hubContext.Clients.Group($"doctor-{appointment.DoctorId}").SendAsync("RefreshQueue");

        if (bookDevice)
            return RedirectToAction(nameof(DevicesController.Reserve), "Devices", new { visitId = visit.Id });

        return RedirectToAction(nameof(Create), ControllerName.Prescriptions, new { visitId = visit.Id });
    }
}
