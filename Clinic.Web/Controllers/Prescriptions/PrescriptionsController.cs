using Clinic.Controllers.Common;
using Clinic.Web.Extensions;

namespace Clinic.Web.Controllers.Prescriptions;

public class PrescriptionsController : BaseController<Prescription, PrescriptionViewModel, PrescriptionFormViewModel>
{
    private readonly IPrescriptionService _prescriptionService;
    private readonly IDoctorService _doctorService;
    private readonly IAppointmentService _appointmentService;
    public PrescriptionsController(IServiceProvider _serviceProvider, IStringLocalizer<Prescription> localization, IPrescriptionService prescriptionService, IDoctorService doctorService, IAppointmentService appointmentService) : base(_serviceProvider, localization)
    {
        _prescriptionService = prescriptionService;
        _doctorService = doctorService;
        _appointmentService = appointmentService;
    }

    public override Task<IActionResult> Index()
    {
        return Task.FromResult<IActionResult>(View());
    }

    [HttpGet]
    public async Task<IActionResult> GetDoctorsForFilter()
    {
        var doctors = await _prescriptionService.GetDoctorsSelectListAsync(cancellationToken: HttpContext.RequestAborted);
        return Json(doctors);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> List([FromForm] IFormCollection form)
    {
        var filters = form.GetFilters();

        var cancellationToken = HttpContext.RequestAborted;
        int? doctorId = null;
        if (User.IsInRole(AppRoles.Doctor))
        {
            doctorId = await _doctorService.GetDoctorIdByUserIdAsync(User.GetUserId() ?? 0, cancellationToken);
            if (!doctorId.HasValue)
                return Forbid();
        }

        // Get new filter parameters
        var filterDoctorId = int.TryParse(form["filterDoctorId"], out var fdId) ? fdId : (int?)null;
        DateTime? fromDate = DateTime.TryParse(form["filterFromDate"], out var fDate) ? fDate : (DateTime?)null;
        DateTime? toDate = DateTime.TryParse(form["filterToDate"], out var tDate) ? tDate : (DateTime?)null;

        var result = await _prescriptionService.GetPagedAsync(filters, doctorId, filterDoctorId, fromDate, toDate, cancellationToken);
        var rows = new List<string>(result.Items.Count);
        foreach (var prescription in result.Items)
            rows.Add(await this.RenderPartialViewAsync(viewName: "_Row", model: prescription));
        return Json(new DataTablesResultViewModel
        {
            Draw = int.Parse(form["draw"]!),
            RecordsTotal = result.TotalCount,
            RecordsFiltered = result.FilteredCount,
            Data = rows
        });
    }

    [Authorize(Roles = AppRoles.Doctor)]
    public override async Task<IActionResult> Create()
    {
        var visitId = Request.Query["visitId"].ToIntOrNull();

        var doctorId = await _doctorService.GetDoctorIdByUserIdAsync(User.GetUserId() ?? 0, cancellationToken: HttpContext.RequestAborted);
        var visit = await _unitOfWork.Repository<Visit>().AsQueryable().Include(v => v.Prescription)
            .FirstOrDefaultAsync(v => v.Id == visitId && v.DoctorId == doctorId);
        if (visit == null) return Forbid();
        if (visit.Prescription != null) return RedirectToAction(nameof(Print), new { id = visit.Prescription.Id });
        var viewModel = await _prescriptionService.GetPrescriptionFormViewModelAsync(visitId, cancellationToken: HttpContext.RequestAborted);

        return View("Form", viewModel);
    }

    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Doctor)]
    public override async Task<IActionResult> Create(PrescriptionFormViewModel formView)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var doctorId = await _doctorService.GetDoctorIdByUserIdAsync(User.GetUserId() ?? 0, cancellationToken: HttpContext.RequestAborted);
        var visit = await _unitOfWork.Repository<Visit>().AsQueryable().Include(v => v.Appointment)
            .Include(v => v.Prescription).FirstOrDefaultAsync(v => v.Id == formView.VisitId && v.DoctorId == doctorId);
        if (visit == null) return Forbid();
        if (visit.Prescription != null) return RedirectToAction(nameof(Print), new { id = visit.Prescription.Id });
        if (!ModelState.IsValid)
            return View("Form", formView);

        var prescription = new Prescription
        {
            VisitId = formView.VisitId!.Value,
            Items = formView.Items.Select(i => new PrescriptionItem
            {
                MedicineName = i.MedicineName,
                Dosage       = i.Dosage,
                Duration     = i.Duration,
            }).ToList()
        };

        await _baseRepository.AddAsync(prescription);
        visit.Prescription = prescription;

        prescription.SetCreatedOn(User.GetUserId());
        await _unitOfWork.Complete();
        visit.PrescriptionId = prescription.Id;
        await _unitOfWork.Complete();
        await transaction.CommitAsync();
        return RedirectToAction("Queue", "Appointments");
    }
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant},{AppRoles.Doctor}")]
    public async Task<IActionResult> Print(int id)
    {
        var cancellationToken = HttpContext.RequestAborted;
        int? doctorId = null;
        if (!User.IsInRole(AppRoles.Admin) && !User.IsInRole(AppRoles.Assistant))
        {
            doctorId = await _doctorService.GetDoctorIdByUserIdAsync(User.GetUserId() ?? 0, cancellationToken);
            if (!doctorId.HasValue)
                return Forbid();
        }

        var viewModel = await _prescriptionService.GetPrescriptionPrintViewModelAsync(id, doctorId, cancellationToken);

        if (viewModel is null)
            return NotFound();

        return View("Print", viewModel);
    }
}
