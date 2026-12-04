using Clinic.Application.Services.Reports;
using Clinic.Application.ViewModels.Reports;
using Clinic.Web.Extensions;
using System.Linq.Dynamic.Core;

namespace Clinic.Web.Controllers.Common;

[Authorize]
public class ReportsController : Controller
{
    private readonly IReportsService _reportsService;
    private readonly IStringLocalizer _localizer;
    private readonly IDoctorService _doctorService;
    private readonly ICurrentUserService _currentUserService;

    public ReportsController(
        IReportsService reportsService,
        IStringLocalizerFactory localizerFactory,
        IDoctorService doctorService,
        ICurrentUserService currentUserService)
    {
        _reportsService = reportsService;
        _localizer = localizerFactory.Create(typeof(ReportsController));
        _doctorService = doctorService;
        _currentUserService = currentUserService;
    }

    public async Task<IActionResult> Index()
    {
        if (User.IsInRole(AppRoles.Doctor))
        {
            var userId = _currentUserService.UserId;
            if (userId.HasValue)
            {
                var doctorId = await _doctorService.GetDoctorIdByUserIdAsync(userId.Value, cancellationToken: HttpContext.RequestAborted);
                return RedirectToAction(nameof(DoctorShiftEarnings), new { doctorId });
            }
        }
        return View();
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> AppointmentsReport(DateTime? startDate = null, DateTime? endDate = null,
        int? doctorId = null, string? format = null)
    {
        ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
        ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
        ViewBag.DoctorId = doctorId;
        var query = _reportsService.GetAppointmentsReportQuery(startDate, endDate, doctorId);
        if (format is not null)
        {
            if (!IsValidExportFormat(format)) return BadRequest();
            var appointments = await query.OrderBy(a => a.AppointmentDate).ThenBy(a => a.Id)
                .Select(a => new { a.Id, a.AppointmentDate, Patient = a.Patient.Name, Doctor = a.Doctor.User.Name, a.Type, a.Status })
                .ToListAsync(HttpContext.RequestAborted);
            return ExportReport(format, "AppointmentsReport", "appointments-report",
                ["RecordId", "AppointmentDate", DisplayNames.Patient, DisplayNames.Doctor, "AppointmentType", "AppointmentStatus"],
                appointments.Select(a => new object?[] { a.Id, a.AppointmentDate, a.Patient, a.Doctor,
                    _localizer[a.Type.ToString()].Value, _localizer[a.Status.ToString()].Value }));
        }
        var summary = await query.GroupBy(a => 1).Select(g => new
        {
            TotalCount = g.Count(),
            CompletedCount = g.Count(a => a.Status == AppointmentStatus.Completed),
            CancelledCount = g.Count(a => a.Status == AppointmentStatus.Cancelled),
            NoShowCount = g.Count(a => a.Status == AppointmentStatus.NoShow)
        }).FirstOrDefaultAsync(HttpContext.RequestAborted);
        ViewBag.TotalCount = summary?.TotalCount ?? 0;
        ViewBag.CompletedCount = summary?.CompletedCount ?? 0;
        ViewBag.CancelledCount = summary?.CancelledCount ?? 0;
        ViewBag.NoShowCount = summary?.NoShowCount ?? 0;
        return View();
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> InvoicesReport(DateTime? startDate = null, DateTime? endDate = null,
        int? doctorId = null, string? format = null)
    {
        ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
        ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
        ViewBag.DoctorId = doctorId;
        var query = _reportsService.GetInvoicesReportQuery(startDate, endDate, doctorId);
        if (format is not null)
        {
            if (!IsValidExportFormat(format)) return BadRequest();
            var invoices = await query.OrderBy(i => i.CreateDate).ThenBy(i => i.Id)
                .Select(i => new { i.Id, i.CreateDate, Patient = i.Patient.Name,
                    Reference = i.Appointment != null ? i.Appointment.Doctor.User.Name : i.DeviceBooking!.Device.Name,
                    i.TotalAmount, i.Discount, i.PaidAmount, i.RefundedAmount, i.Status })
                .ToListAsync(HttpContext.RequestAborted);
            return ExportReport(format, "InvoicesReport", "invoices-report",
                ["RecordId", "Date", DisplayNames.Patient, "DeviceOrDoctor", "TotalAmount", "Discount", "PaidAmount", "RefundedAmount", "CashHeld", "InvoiceStatus"],
                invoices.Select(i => new object?[] { i.Id, i.CreateDate, i.Patient, i.Reference, i.TotalAmount, i.Discount ?? 0m,
                    i.PaidAmount, i.RefundedAmount, i.PaidAmount - i.RefundedAmount, _localizer[i.Status.ToString()].Value }));
        }
        var summary = await query.GroupBy(i => 1).Select(g => new
        {
            TotalCount = g.Count(),
            TotalAmount = g.Sum(i => i.TotalAmount),
            NetAmount = g.Sum(i => i.PaidAmount - i.RefundedAmount),
            PaidCount = g.Count(i => i.Status == InvoiceStatus.Paid)
        }).FirstOrDefaultAsync(HttpContext.RequestAborted);
        ViewBag.TotalCount = summary?.TotalCount ?? 0;
        ViewBag.TotalAmount = summary?.TotalAmount ?? 0m;
        ViewBag.NetAmount = summary?.NetAmount ?? 0m;
        ViewBag.PaidCount = summary?.PaidCount ?? 0;
        return View();
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant},{AppRoles.Doctor}")]
    public async Task<IActionResult> DoctorShiftEarnings(int doctorId, DateTime? date = null, string? format = null)
    {
        if (User.IsInRole(AppRoles.Doctor))
        {
            var userId = _currentUserService.UserId;
            var currentDoctorId = userId.HasValue
                ? await _doctorService.GetDoctorIdByUserIdAsync(userId.Value, cancellationToken: HttpContext.RequestAborted)
                : null;
            if (currentDoctorId != doctorId)
                return Forbid();
        }

        if (format is not null && !IsValidExportFormat(format)) return BadRequest();
        var model = await _reportsService.GetDoctorShiftEarningsAsync(doctorId, date, cancellationToken: HttpContext.RequestAborted);
        if (model == null) return NotFound();
        if (format is not null)
        {
            return ExportReport(format, "DoctorShiftEarnings", "doctor-shift-earnings",
                [DisplayNames.Doctor, "Date", "ShiftStart", "ShiftEnd", "TotalAppointments", "TotalCompleted", "TotalEarnings"],
                [[model.DoctorName, model.ReportDate.ToString("yyyy-MM-dd"), model.ShiftStartTime?.ToString(@"hh\:mm"),
                    model.ShiftEndTime?.ToString(@"hh\:mm"), model.TotalAppointments, model.CompletedAppointments, model.TotalEarnings]]);
        }
        return View(model);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> PatientVisitsReport(string? format = null)
    {
        var query = _reportsService.GetPatientVisitReportQuery();
        if (format is not null)
        {
            if (!IsValidExportFormat(format)) return BadRequest();
            var patients = await query.OrderBy(p => p.PatientName).ThenBy(p => p.PatientId).ToListAsync(HttpContext.RequestAborted);
            return ExportReport(format, "PatientVisitsReport", "patient-visits-report",
                ["RecordId", DisplayNames.Patient, "TotalVisits", "LastVisitDate", "TotalSpent"],
                patients.Select(p => new object?[] { p.PatientId, p.PatientName, p.TotalVisits, p.LastVisitDate, p.TotalSpent }));
        }
        var summary = await query.GroupBy(p => 1).Select(g => new
        {
            PatientsCount = g.Count(),
            VisitsCount = g.Sum(p => p.TotalVisits),
            TotalSpent = g.Sum(p => p.TotalSpent)
        }).FirstOrDefaultAsync(HttpContext.RequestAborted);
        ViewBag.PatientsCount = summary?.PatientsCount ?? 0;
        ViewBag.VisitsCount = summary?.VisitsCount ?? 0;
        ViewBag.TotalSpent = summary?.TotalSpent ?? 0m;
        return View();
    }

    private bool IsValidExportFormat(string format) => ModelState.IsValid && format is "pdf" or "xlsx";

    private IActionResult ExportReport(string format, string title, string fileName, string[] headers, IEnumerable<object?[]> rows) =>
        this.ExportTable(format, new ExportTable(_localizer[title].Value, fileName,
            headers.Select(header => _localizer[header].Value).ToArray(), rows.ToList()));

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> AppointmentsList([FromForm] IFormCollection form, DateTime? startDate = null, DateTime? endDate = null, int? doctorId = null)
    {
        var filters = form.GetFilters();
        var query = _reportsService.GetAppointmentsReportQuery(startDate, endDate, doctorId);
        var totalCount = await query.CountAsync(HttpContext.RequestAborted);
        query = query.ApplySearchWithInt(filters.SearchValue, a => a.Id, a => a.Patient.Name, a => a.Doctor.User.Name);
        var filteredCount = await query.CountAsync(HttpContext.RequestAborted);
        var sortColumns = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [nameof(AppointmentReportViewModel.Id)] = nameof(Appointment.Id),
            [nameof(AppointmentReportViewModel.AppointmentDate)] = nameof(Appointment.AppointmentDate),
            [nameof(AppointmentReportViewModel.QueueNumber)] = nameof(Appointment.QueueNumber),
            [nameof(AppointmentReportViewModel.PatientName)] = "Patient.Name",
            [nameof(AppointmentReportViewModel.DoctorName)] = "Doctor.User.Name",
            [nameof(AppointmentReportViewModel.Status)] = nameof(Appointment.Status),
            [nameof(AppointmentReportViewModel.Type)] = nameof(Appointment.Type),
            [nameof(AppointmentReportViewModel.CheckInTime)] = nameof(Appointment.CheckInTime)
        };
        query = ((IOrderedQueryable<Appointment>)query.ApplySort(filters.SortColumn, filters.SortColumnDirection, sortColumns))
            .ThenByDescending(a => a.Id);
        var items = await query.Skip(filters.Skip).Take(filters.PageSize)
            .Select(a => new AppointmentReportViewModel
            {
                Id = a.Id,
                AppointmentDate = a.AppointmentDate,
                BookingMode = a.BookingMode,
                QueueNumber = a.QueueNumber,
                PatientName = a.Patient.Name,
                DoctorName = a.Doctor.User.Name,
                Status = a.Status.ToString(),
                Type = a.Type.ToString(),
                CheckInTime = a.CheckInTime
            }).ToListAsync(HttpContext.RequestAborted);
        var rows = new List<string>();
        foreach (var item in items)
            rows.Add(await this.RenderPartialViewAsync("_AppointmentRow", item));
        return Json(new DataTablesResultViewModel
        {
            Draw = int.Parse(form["draw"]!),
            RecordsTotal = totalCount,
            RecordsFiltered = filteredCount,
            Data = rows
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public Task<IActionResult> InvoicesList([FromForm] IFormCollection form, DateTime? startDate = null, DateTime? endDate = null, int? doctorId = null)
        => InvoiceRows(form, _reportsService.GetInvoicesReportQuery(startDate, endDate, doctorId), "_InvoiceRow");

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant},{AppRoles.Doctor}")]
    public async Task<IActionResult> DoctorShiftInvoicesList([FromForm] IFormCollection form, int doctorId, DateTime? date = null)
    {
        if (User.IsInRole(AppRoles.Doctor))
        {
            var userId = _currentUserService.UserId;
            var currentDoctorId = userId.HasValue
                ? await _doctorService.GetDoctorIdByUserIdAsync(userId.Value, cancellationToken: HttpContext.RequestAborted)
                : null;
            if (currentDoctorId != doctorId)
                return Forbid();
        }
        var reportDate = (date ?? DateTime.UtcNow.Date).Date;
        var query = _reportsService.GetInvoicesReportQuery(doctorId: doctorId)
            .Where(i => (i.Appointment != null ? i.Appointment.AppointmentDate : i.DeviceBooking!.StartsAt).Date == reportDate);
        return await InvoiceRows(form, query, "_ShiftInvoiceRow");
    }

    private async Task<IActionResult> InvoiceRows(IFormCollection form, IQueryable<Invoice> query, string rowView)
    {
        var filters = form.GetFilters();
        var totalCount = await query.CountAsync(HttpContext.RequestAborted);
        query = query.ApplySearchWithInt(filters.SearchValue, i => i.Id, i => i.Patient.Name,
            i => i.Appointment != null ? i.Appointment.Doctor.User.Name : i.DeviceBooking!.Device.Name);
        var filteredCount = await query.CountAsync(HttpContext.RequestAborted);
        var sortColumns = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [nameof(InvoiceReportViewModel.Id)] = nameof(Invoice.Id),
            [nameof(InvoiceReportViewModel.CreateDate)] = nameof(Invoice.CreateDate),
            [nameof(InvoiceReportViewModel.PatientName)] = "Patient.Name",
            [nameof(InvoiceReportViewModel.DoctorName)] = "Appointment.Doctor.User.Name",
            [nameof(InvoiceReportViewModel.TotalAmount)] = nameof(Invoice.TotalAmount),
            [nameof(InvoiceReportViewModel.Discount)] = nameof(Invoice.Discount),
            [nameof(InvoiceReportViewModel.PaidAmount)] = nameof(Invoice.PaidAmount),
            [nameof(InvoiceReportViewModel.RefundedAmount)] = nameof(Invoice.RefundedAmount),
            [nameof(InvoiceReportViewModel.Status)] = nameof(Invoice.Status)
        };
        var descending = string.Equals(filters.SortColumnDirection, "desc", StringComparison.OrdinalIgnoreCase);
        query = filters.SortColumn switch
        {
            nameof(InvoiceReportViewModel.DoctorName) => descending
                ? query.OrderByDescending(i => i.Appointment != null ? i.Appointment.Doctor.User.Name : i.DeviceBooking!.Device.Name)
                : query.OrderBy(i => i.Appointment != null ? i.Appointment.Doctor.User.Name : i.DeviceBooking!.Device.Name),
            nameof(InvoiceReportViewModel.NetAmount) => descending
                ? query.OrderByDescending(i => i.TotalAmount - (i.Discount ?? 0))
                : query.OrderBy(i => i.TotalAmount - (i.Discount ?? 0)),
            nameof(InvoiceReportViewModel.CashHeld) => descending
                ? query.OrderByDescending(i => i.PaidAmount - i.RefundedAmount)
                : query.OrderBy(i => i.PaidAmount - i.RefundedAmount),
            _ => query.ApplySort(filters.SortColumn, filters.SortColumnDirection, sortColumns)
        };
        var items = await ((IOrderedQueryable<Invoice>)query).ThenByDescending(i => i.Id).Skip(filters.Skip).Take(filters.PageSize)
            .Select(i => new InvoiceReportViewModel
            {
                Id = i.Id,
                CreateDate = i.CreateDate,
                PatientName = i.Patient.Name,
                DoctorName = i.Appointment != null ? i.Appointment.Doctor.User.Name : i.DeviceBooking!.Device.Name,
                TotalAmount = i.TotalAmount,
                Discount = i.Discount,
                PaidAmount = i.PaidAmount,
                RefundedAmount = i.RefundedAmount,
                Status = i.Status.ToString()
            }).ToListAsync(HttpContext.RequestAborted);
        var rows = new List<string>();
        foreach (var item in items)
            rows.Add(await this.RenderPartialViewAsync(rowView, item));
        return Json(new DataTablesResultViewModel
        {
            Draw = int.Parse(form["draw"]!),
            RecordsTotal = totalCount,
            RecordsFiltered = filteredCount,
            Data = rows
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
    public async Task<IActionResult> PatientVisitsList([FromForm] IFormCollection form)
    {
        var filters = form.GetFilters();
        var query = _reportsService.GetPatientVisitReportQuery();
        var totalCount = await query.CountAsync(HttpContext.RequestAborted);
        query = query.ApplySearchWithInt(filters.SearchValue, p => p.PatientId, p => p.PatientName);
        var filteredCount = await query.CountAsync(HttpContext.RequestAborted);
        var sortColumns = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [nameof(PatientVisitReportViewModel.PatientId)] = nameof(PatientVisitReportViewModel.PatientId),
            [nameof(PatientVisitReportViewModel.PatientName)] = nameof(PatientVisitReportViewModel.PatientName),
            [nameof(PatientVisitReportViewModel.TotalVisits)] = nameof(PatientVisitReportViewModel.TotalVisits),
            [nameof(PatientVisitReportViewModel.TotalSpent)] = nameof(PatientVisitReportViewModel.TotalSpent),
            [nameof(PatientVisitReportViewModel.LastVisitDate)] = nameof(PatientVisitReportViewModel.LastVisitDate)
        };
        var sortField = sortColumns.TryGetValue(filters.SortColumn ?? "", out var field) ? field : nameof(PatientVisitReportViewModel.PatientId);
        var direction = string.Equals(filters.SortColumnDirection, "desc", StringComparison.OrdinalIgnoreCase) ? "descending" : "ascending";
        var items = await query.OrderBy($"{sortField} {direction}").ThenBy("PatientId descending")
            .Skip(filters.Skip).Take(filters.PageSize).ToListAsync(HttpContext.RequestAborted);
        var rows = new List<string>();
        foreach (var item in items)
            rows.Add(await this.RenderPartialViewAsync("_PatientVisitRow", item));
        return Json(new DataTablesResultViewModel
        {
            Draw = int.Parse(form["draw"]!),
            RecordsTotal = totalCount,
            RecordsFiltered = filteredCount,
            Data = rows
        });
    }
}
