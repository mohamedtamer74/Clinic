using Clinic.Controllers.Common;
using Clinic.Web.Extensions;
using Clinic.Web.Hubs;
using Microsoft.AspNetCore.SignalR;
using System.Linq.Dynamic.Core;

namespace Clinic.Web.Controllers;

[Authorize]
public class InvoicesController : BaseController<Invoice, InvoiceViewModel, InvoiceFormViewModel>
{
    private readonly IInvoiceService _invoiceService;
    private readonly IDoctorService _doctorService;
    private readonly IBaseRepository<Appointment> _appointmentRepository;
    private readonly IBaseRepository<Patient> _patientsRepository;
    private readonly IHubContext<AppointmentHub> _hubContext;


    public InvoicesController(
        IServiceProvider serviceProvider,
        IStringLocalizer<Invoice> localization,
        IDoctorService doctorService,
        IInvoiceService invoiceService,
        IBaseRepository<Appointment> appointmentsRepository,
        IBaseRepository<Patient> patientsRepository,
        IHubContext<AppointmentHub> hubContext) : base(serviceProvider, localization)
    {
        _doctorService = doctorService;
        _invoiceService = invoiceService;
        _appointmentRepository = appointmentsRepository;
        _patientsRepository = patientsRepository;
        _hubContext = hubContext;
    }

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
        var userId = User.GetUserId();
        var doctorId = await _doctorService.GetDoctorIdByUserIdAsync(userId ?? 0, cancellationToken: HttpContext.RequestAborted);
        var filterStatus = int.TryParse(form["filterInvoiceStatus"], out var fsId) ? fsId : 0;
        var filterDoctorId = int.TryParse(form["filterDoctorId"], out var fdId) && fdId > 0 ? fdId : (int?)null;

        var cancellationToken = HttpContext.RequestAborted;
        var query = _baseRepository.AsQueryable().AsNoTracking();

        if (doctorId.HasValue)
            query = query.ForDoctor(doctorId.Value);

        if (filterDoctorId.HasValue)
            query = query.ForDoctor(filterDoctorId.Value);

        if (filterStatus > 0)
            query = query.Where(i => (int)i.Status == filterStatus);

        var totalCount = await query.CountAsync(cancellationToken);

        query = query.ApplySearchWithInt(
            filters.SearchValue,
            i => i.Id,
            i => i.Patient.Name,
            i => i.Appointment != null ? i.Appointment.Doctor.User.Name :
                i.DeviceBooking!.Visit != null ? i.DeviceBooking.Visit.Doctor.User.Name : "",
            i => i.DeviceBooking != null ? i.DeviceBooking.Device.Name : "");

        var filteredCount = await query.CountAsync(cancellationToken);

        var sortColumns = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [nameof(InvoiceViewModel.PatientName)] = "Patient.Name",
            [nameof(InvoiceViewModel.DoctorName)] = "Appointment.Doctor.User.Name",
            [nameof(InvoiceViewModel.TotalAmount)] = nameof(Invoice.TotalAmount),
            [nameof(InvoiceViewModel.Status)] = nameof(Invoice.Status),
            [nameof(InvoiceViewModel.CreatedOn)] = nameof(Invoice.CreateDate)
        };

        query = filters.SortColumn == nameof(InvoiceViewModel.DoctorName)
            ? string.Equals(filters.SortColumnDirection, "desc", StringComparison.OrdinalIgnoreCase)
                ? query.OrderByDescending(i => i.Appointment != null ? i.Appointment.Doctor.User.Name : i.DeviceBooking!.Device.Name)
                : query.OrderBy(i => i.Appointment != null ? i.Appointment.Doctor.User.Name : i.DeviceBooking!.Device.Name)
            : query.ApplySort(filters.SortColumn, filters.SortColumnDirection, sortColumns);

        var items = await query
            .Skip(filters.Skip)
            .Take(filters.PageSize)
            .ProjectToType<InvoiceViewModel>()
            .ToListAsync(cancellationToken);

        await SetCheckInAvailabilityAsync(items);

        var rows = new List<string>();
        foreach (var invoice in items)
            rows.Add(await this.RenderPartialViewAsync(viewName: "_Row", model: invoice));

        return Json(new DataTablesResultViewModel
        {
            Draw = int.Parse(form["draw"]!),
            RecordsTotal = totalCount,
            RecordsFiltered = filteredCount,
            Data = rows
        });
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public override async Task<IActionResult> Create()
    {
        var viewModel = new InvoiceFormViewModel
        {
            Status = InvoiceStatus.Unpaid,
            Patients = [.. _patientsRepository.AsQueryable().Where(p => p.LastAction != LastActionName.Delete).ProjectToType<SelectListItem>()],
        };

        viewModel.SelectStatus = GetInvoiceStatusList(viewModel);

        return PartialView("_Form", viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public override async Task<IActionResult> Create(InvoiceFormViewModel viewModel)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var appointment = await _appointmentRepository.AsQueryable().Include(a => a.Invoice)
            .FirstOrDefaultAsync(a => a.Id == viewModel.AppointmentId && a.PatientId == viewModel.PatientId);
        if (appointment == null || appointment.Invoice != null || viewModel.Status != InvoiceStatus.Unpaid ||
            viewModel.TotalAmount < 0 || viewModel.Discount < 0 || viewModel.Discount > viewModel.TotalAmount ||
            decimal.Round(viewModel.TotalAmount, 2) != viewModel.TotalAmount ||
            decimal.Round(viewModel.Discount ?? 0m, 2) != (viewModel.Discount ?? 0m))
            return BadRequest(_localization["InvalidInvoice"].Value);
        if (!ModelState.IsValid)
        {
            viewModel.Patients = [.. _patientsRepository.AsQueryable().Where(p => p.LastAction != LastActionName.Delete).ProjectToType<SelectListItem>()];
            viewModel.SelectStatus = GetInvoiceStatusList(viewModel);
            return PartialView("_Form", viewModel);
        }

        var invoice = new Invoice
        {
            PatientId = viewModel.PatientId,
            AppointmentId = viewModel.AppointmentId,
            TotalAmount = viewModel.TotalAmount,
            Discount = viewModel.Discount,
            Status = viewModel.Status
        };

        invoice.SetCreatedOn(User.GetUserId());
        invoice.RecordIssue(User.GetUserId());
        await _baseRepository.AddAsync(invoice);
        await _unitOfWork.Complete();
        await transaction.CommitAsync();

        var view = await _baseRepository.AsQueryable()
            .Where(x => x.Id == invoice.Id)
            .ProjectToType<InvoiceViewModel>()
            .FirstOrDefaultAsync();

        if (view != null)
            await SetCheckInAvailabilityAsync([view]);

        return PartialView("_Row", view);
    }
    
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> GetPatientAppointments(int patientId)
    {
        var appointments = await _appointmentRepository.AsQueryable().AsNoTracking()
            .Include(a => a.Doctor)
                .ThenInclude(d => d.User)
            .Include(a => a.Invoice)
            .Where(a => a.PatientId == patientId && a.Invoice == null)
            .OrderByDescending(a => a.AppointmentDate)
            .Select(a => new
            {
                Value = a.Id.ToString(),
                Text = $"{a.AppointmentDate.ToString(a.BookingMode == ClinicBookingMode.Timed ? "yyyy-MM-dd HH:mm" : "yyyy-MM-dd")} - {_localization[DisplayNames.Dr]}. {a.Doctor.User.Name} ({_localization[a.Type.ToString()].Value})"
            })
            .ToListAsync(HttpContext.RequestAborted);

        return Json(appointments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> MarkAsPaid(int id, bool returnToHistory = false)
    {
        var result = await _invoiceService.PayAndCheckInAsync(id, User.GetUserId());
        if (!result.Success && returnToHistory)
        {
            TempData["WorkflowError"] = _localization[result.Error!].Value;
            return RedirectToAction(nameof(History), new { id });
        }
        if (!result.Success)
            return BadRequest(_localization[result.Error!].Value);
        if (result.DoctorId > 0)
            await _hubContext.Clients.Group($"doctor-{result.DoctorId}").SendAsync("RefreshQueue");
        return returnToHistory ? RedirectToAction(nameof(History), new { id }) : Ok();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> MarkAsRefunded(int id, Guid version, bool returnToHistory = false)
    {
        var result = await _invoiceService.ConfirmRefundAsync(id, version, User.GetUserId());
        if (!result.Success && returnToHistory)
        {
            TempData["WorkflowError"] = _localization[result.Error!].Value;
            return RedirectToAction(nameof(History), new { id });
        }
        if (!result.Success)
            return BadRequest(_localization[result.Error!].Value);
        if (result.DoctorId > 0)
            await _hubContext.Clients.Group($"doctor-{result.DoctorId}").SendAsync("RefreshQueue");
        return returnToHistory ? RedirectToAction(nameof(History), new { id }) : Ok();
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> Export(int id, string format, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || format is not ("pdf" or "xlsx"))
            return BadRequest();

        var invoice = await _baseRepository.AsQueryable().AsNoTracking().Where(i => i.Id == id)
            .Select(i => new { i.Id, i.CreateDate, Patient = i.Patient.Name,
                Reference = i.Appointment != null ? i.Appointment.Doctor.User.Name : i.DeviceBooking!.Device.Name,
                i.TotalAmount, i.Discount, i.PaidAmount, i.RefundedAmount, i.Status })
            .FirstOrDefaultAsync(cancellationToken);
        if (invoice is null)
            return NotFound();

        string[] headings = ["RecordId", "Date", DisplayNames.Patient, "DeviceOrDoctor", "TotalAmount", "Discount", "NetAmount",
            "PaidAmount", "RefundedAmount", "CashHeld", "InvoiceStatus"];
        var title = $"{_localization["Invoice"].Value} #{invoice.Id}";
        return this.ExportTable(format, new ExportTable(title, $"invoice-{invoice.Id}",
            headings.Select(key => _localization[key].Value).ToArray(),
            [[invoice.Id, invoice.CreateDate, invoice.Patient, invoice.Reference, invoice.TotalAmount, invoice.Discount ?? 0m,
                invoice.TotalAmount - (invoice.Discount ?? 0m), invoice.PaidAmount, invoice.RefundedAmount,
                invoice.PaidAmount - invoice.RefundedAmount, _localization[invoice.Status.ToString()].Value]]));
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> History(int id)
    {
        var invoice = await _baseRepository.AsQueryable().AsNoTracking().AsSplitQuery().Include(i => i.Appointment)
            .Include(i => i.DeviceBooking).ThenInclude(booking => booking!.Device)
            .Include(i => i.DeviceBooking).ThenInclude(booking => booking!.ServiceLines)
            .Include(i => i.Patient).Include(i => i.Transactions).ThenInclude(t => t.CreatedBy)
            .Include(i => i.AuditEntries)
            .FirstOrDefaultAsync(i => i.Id == id, HttpContext.RequestAborted);
        if (invoice == null)
            return NotFound();
        return View(invoice);
    }

    private async Task SetCheckInAvailabilityAsync(IEnumerable<InvoiceViewModel> items)
    {
        var now = ClinicBookingCalendar.Now;
        var doctorIds = items.Select(i => i.DoctorId).Distinct().ToArray();
        var activeDoctorIds = (await _unitOfWork.Repository<DoctorSchedule>().AsQueryable().AsNoTracking()
            .Where(s => doctorIds.Contains(s.DoctorId) && s.DayOfWeek == now.DayOfWeek &&
                s.StartTime <= now.TimeOfDay && now.TimeOfDay < s.EndTime)
            .Select(s => s.DoctorId).ToListAsync(HttpContext.RequestAborted)).ToHashSet();
        foreach (var item in items)
            item.CanCheckIn = item.AppointmentDate.Date == now.Date && item.AppointmentStatus == AppointmentStatus.Booked &&
                !item.CheckInTime.HasValue && item.Status != InvoiceStatus.Refunded && activeDoctorIds.Contains(item.DoctorId);
    }

    [NonAction]
    public override Task<IActionResult> Edit(int id) => Task.FromResult<IActionResult>(BadRequest());
    [NonAction]
    public override Task<IActionResult> Edit(InvoiceFormViewModel model) => Task.FromResult<IActionResult>(BadRequest());
    [NonAction]
    public override Task<IActionResult> Delete(int id) => Task.FromResult<IActionResult>(BadRequest());
    [NonAction]
    public override Task<IActionResult> Restore(int id) => Task.FromResult<IActionResult>(BadRequest());
    private List<SelectListItem> GetInvoiceStatusList(InvoiceFormViewModel viewModel)
    {
        viewModel.SelectStatus = Enum.GetValues(typeof(InvoiceStatus))
            .Cast<InvoiceStatus>()
            .Where(i => i == InvoiceStatus.Unpaid)
            .Select(i => new SelectListItem
            {
                Value = ((int)i).ToString(),
                Text = _localization[i.ToString()]
            }).ToList();

        return viewModel.SelectStatus;
    }

}
