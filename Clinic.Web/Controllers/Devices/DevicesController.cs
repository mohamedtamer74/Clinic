using System.Globalization;
using Clinic.Web.Helpers;

namespace Clinic.Web.Controllers;

[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant},{AppRoles.Doctor}")]
public sealed class DevicesController(IUnitOfWork unitOfWork, DeviceBookingService bookingService,
    IStringLocalizer<DevicesController> localizer) : Controller
{
    private const string ReceptionRoles = $"{AppRoles.Admin},{AppRoles.Assistant}";
    private bool IsReception => User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Assistant);

    [HttpGet]
    [Authorize(Roles = ReceptionRoles)]
    public async Task<IActionResult> Index(DateOnly? date, int? deviceId, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || date == DateOnly.MaxValue)
            return BadRequest();

        var day = date ?? ClinicBookingCalendar.Today;
        var start = day.ToDateTime(TimeOnly.MinValue);
        var end = start.AddDays(1);
        var devices = await unitOfWork.Repository<ClinicDevice>().AsQueryable().AsNoTracking()
            .OrderBy(device => device.Name).ToListAsync(cancellationToken);
        var bookings = await unitOfWork.Repository<DeviceBooking>().AsQueryable().AsNoTracking()
            .Include(booking => booking.Device).Include(booking => booking.Patient).Include(booking => booking.Invoice)
            .Where(booking => booking.StartsAt >= start && booking.StartsAt < end && (!deviceId.HasValue || booking.DeviceId == deviceId))
            .OrderBy(booking => booking.StartsAt).ThenBy(booking => booking.Id).ToListAsync(cancellationToken);
        return View(new DeviceCalendarModel(day, deviceId, devices, bookings));
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Configure(int? id, CancellationToken cancellationToken)
    {
        if (id is null)
            return View(new DeviceFormModel());

        var device = await unitOfWork.Repository<ClinicDevice>().AsQueryable().AsNoTracking()
            .FirstOrDefaultAsync(device => device.Id == id, cancellationToken);
        if (device is null)
            return NotFound();

        return View(new DeviceFormModel
        {
            Id = device.Id, Version = device.Version, Name = device.Name
        });
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Configure(DeviceFormModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await using var transaction = await unitOfWork.BeginTransactionAsync();
        var repository = unitOfWork.Repository<ClinicDevice>();
        var name = model.Name.Trim();
        if (await repository.AsQueryable(includeSoftDeleted: true).AnyAsync(
            device => device.Name == name && device.Id != model.Id, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Name), localizer["DeviceNameTaken"]);
            return View(model);
        }
        var device = model.Id.HasValue
            ? await repository.AsQueryable().FirstOrDefaultAsync(device => device.Id == model.Id, cancellationToken)
            : new ClinicDevice();
        if (device is null)
            return NotFound();
        if (model.Id.HasValue && device.Version != model.Version)
            return Conflict(localizer["WorkflowChanged"].Value);

        device.Name = name;
        var userId = User.GetUserId();
        if (model.Id.HasValue)
            device.SetLastUpdatedOn(userId);
        else
        {
            device.SetCreatedOn(userId);
            await repository.AddAsync(device);
        }

        await unitOfWork.Complete();
        await transaction.CommitAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Reserve(int? visitId, int? patientId, int? deviceId, DateOnly? date,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest();
        var model = new DeviceReservationModel { VisitId = visitId, PatientId = patientId, DeviceId = deviceId ?? 0,
            Date = date ?? ClinicBookingCalendar.Today };
        return await PrepareReservationAsync(model, cancellationToken) ? View(model) : Forbid();
    }

    [HttpPost]
    public async Task<IActionResult> Reserve(DeviceReservationModel model, CancellationToken cancellationToken)
    {
        if (!await PrepareReservationAsync(model, cancellationToken))
            return Forbid();
        if (!ModelState.IsValid)
            return View(model);

        var userId = User.GetUserId();
        if (!IsReception && !userId.HasValue)
            return Forbid();
        var result = await bookingService.BookAsync(model.DeviceId, model.PatientId, model.VisitId,
            IsReception ? null : userId, model.Date!.Value, model.Start!.Value, model.End!.Value, userId, cancellationToken);
        if (result.Error is { } error)
        {
            ModelState.AddModelError(string.Empty, localizer[error]);
            return View(model);
        }

        TempData["DeviceBookingSaved"] = true;
        if (IsReception)
            return RedirectToAction(nameof(Index), new { date = model.Date, deviceId = model.DeviceId });

        return RedirectToAction(nameof(VisitsController.Details), "Visits", new { id = model.VisitId });
    }

    [HttpGet]
    public async Task<IActionResult> Availability(int deviceId, DateOnly? date, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || date is null)
            return BadRequest();
        var slots = await bookingService.GetAvailabilityAsync(deviceId, date.Value, cancellationToken);
        var day = date.Value.ToDateTime(TimeOnly.MinValue);
        return Json(slots.Select(slot => new { slot.Start, slot.End,
            StartLabel = FormatTime(day.AddMinutes(slot.Start)),
            EndLabel = slot.End == 1440 ? localizer["DeviceBookingMidnight"].Value : FormatTime(day.AddMinutes(slot.End))
        }));
    }

    [HttpGet]
    public async Task<IActionResult> Complete(int id, CancellationToken cancellationToken)
    {
        var model = new DeviceCompletionModel { Id = id };
        if (!await PrepareCompletionAsync(model, cancellationToken))
            return NotFound();
        if (model.Booking!.Status != DeviceBookingStatus.Confirmed || model.Booking.StartsAt > ClinicBookingCalendar.Now)
            return Conflict(localizer["DeviceBookingStatusUnavailable"].Value);
        model.Version = model.Booking.Version;
        if (model.Booking.Invoice is null)
            model.Services.Add(new());
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Complete(DeviceCompletionModel model, CancellationToken cancellationToken)
    {
        if (!await PrepareCompletionAsync(model, cancellationToken))
            return NotFound();
        if (model.Services.Count > DeviceBookingService.MaxServiceLines)
            ModelState.AddModelError(nameof(model.Services), localizer["DeviceBookingInvalidServices"]);
        if (!ModelState.IsValid)
            return View(model);

        var userId = User.GetUserId();
        if (!IsReception && !userId.HasValue)
            return Forbid();
        var result = await bookingService.CompleteAsync(model.Id, model.Version, model.ActualMinutes,
            model.Services.Select(line => new DeviceBookingService.ServiceUse(line.ServiceId, line.Quantity)).ToArray(),
            IsReception ? null : userId, userId, cancellationToken);
        if (result.Error is "WorkflowChanged" or "DeviceBookingStatusUnavailable")
            return Conflict(localizer[result.Error].Value);
        if (result.Error is { } error)
        {
            ModelState.AddModelError(string.Empty, localizer[error]);
            return View(model);
        }

        return IsReception
            ? RedirectToAction(nameof(InvoicesController.History), "Invoices", new { id = result.InvoiceId })
            : RedirectToAction(nameof(VisitsController.Details), "Visits", new { id = model.Booking!.VisitId });
    }

    [HttpPost]
    [Authorize(Roles = ReceptionRoles)]
    public async Task<IActionResult> ChangeStatus(int id, Guid version, DeviceBookingStatus status, DateOnly date, int? deviceId,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest();
        var error = await bookingService.ChangeStatusAsync(id, version, status, User.GetUserId(), cancellationToken);
        if (error is not null)
            TempData["WorkflowError"] = localizer[error].Value;
        return RedirectToAction(nameof(Index), new { date, deviceId });
    }

    private async Task<bool> PrepareReservationAsync(DeviceReservationModel model, CancellationToken cancellationToken)
    {
        if (model.VisitId.HasValue)
        {
            var userId = User.GetUserId();
            var visit = await unitOfWork.Repository<Visit>().AsQueryable().AsNoTracking()
                .Where(visit => visit.Id == model.VisitId && (IsReception || visit.Doctor.UserId == userId))
                .Select(visit => new { visit.PatientId, Name = visit.Patient.Name }).FirstOrDefaultAsync(cancellationToken);
            if (visit is null)
                return false;
            model.PatientId = visit.PatientId;
            ModelState.Remove(nameof(model.PatientId));
            model.PatientName = visit.Name;
        }
        else
        {
            if (!IsReception)
                return false;
            model.Patients = await unitOfWork.Repository<Patient>().AsQueryable().AsNoTracking()
                .OrderBy(patient => patient.Name)
                .Select(patient => new SelectListItem(patient.Name + " · " + patient.Contact.PhoneNumber, patient.Id.ToString()))
                .ToListAsync(cancellationToken);
        }

        model.Devices = await unitOfWork.Repository<ClinicDevice>().AsQueryable().AsNoTracking()
            .Where(device => device.IsActive).OrderBy(device => device.Name)
            .Select(device => new SelectListItem(device.Name, device.Id.ToString())).ToListAsync(cancellationToken);
        return true;
    }

    private async Task<bool> PrepareCompletionAsync(DeviceCompletionModel model, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var isReception = IsReception;
        model.Booking = await unitOfWork.Repository<DeviceBooking>().AsQueryable().AsNoTracking()
            .Include(booking => booking.Device).Include(booking => booking.Patient).Include(booking => booking.Invoice)
            .FirstOrDefaultAsync(booking => booking.Id == model.Id &&
                (isReception || userId.HasValue && booking.Visit != null && booking.Visit.Doctor.UserId == userId), cancellationToken);
        if (model.Booking is null)
            return false;
        if (model.Booking.Invoice is null)
            model.Catalog = await unitOfWork.Repository<BillableService>().AsQueryable().AsNoTracking()
                .OrderBy(service => service.Name).ToListAsync(cancellationToken);
        return true;
    }

    private static string FormatTime(DateTime date) => date.ToString("h:mm tt", CultureInfo.CurrentUICulture);
}
