using System.Security.Cryptography;
using System.Text.Json;
using Clinic.Web.Extensions;
using Clinic.Web.Jobs;
using Hangfire;
using Microsoft.AspNetCore.DataProtection;
using Clinic.Web.Middlewares;

namespace Clinic.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ClinicSetupController(
    IClinicBookingConfiguration configuration,
    ClinicBookingChangePreviewService previewService,
    IClinicBookingForceOperations operations,
    IDataProtectionProvider dataProtection,
    IStringLocalizer<ClinicSetupController> localizer, ClinicPortalScope portal) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var settings = await configuration.GetSettingsAsync(cancellationToken);
        if (settings is null)
            return View(new ClinicSetupViewModel());

        if (portal.Enabled)
            return RedirectToAction(nameof(AppointmentsController.Index), "Appointments");

        var today = ClinicBookingCalendar.Today;
        var pending = settings.HasPendingChangeOn(today);
        return View(new ClinicSetupViewModel(settings.GetModeOn(today), IsConfigured: true,
            pending ? settings.ScheduledMode : null, pending ? settings.ScheduledEffectiveDate : null,
            await operations.GetLatestAsync(cancellationToken)));
    }

    [HttpPost]
    public async Task<IActionResult> Save([FromForm] ClinicBookingMode? mode, CancellationToken cancellationToken)
    {
        if (mode is not (ClinicBookingMode.Queue or ClinicBookingMode.Timed) || !ModelState.IsValid)
        {
            ModelState.Remove(nameof(ClinicSetupViewModel.Mode));
            ModelState.AddModelError(nameof(ClinicSetupViewModel.Mode), localizer["ClinicSetupRequiredMode"].Value);
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View("Index", new ClinicSetupViewModel());
        }

        var savedMode = await configuration.InitializeAsync(mode.Value, cancellationToken);
        if (portal.Enabled)
            return RedirectToAction(nameof(AppointmentsController.Index), "Appointments");

        return savedMode == mode
            ? RedirectToAction(nameof(HomeController.Index), "Home")
            : RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> PreviewChange(DateOnly? effectiveDate, CancellationToken cancellationToken)
    {
        var settings = await configuration.GetSettingsAsync(cancellationToken);
        if (settings is null)
            return RedirectToAction(nameof(Index));

        var today = ClinicBookingCalendar.Today;
        var earliestDate = today.AddDays(1);
        var currentMode = settings.GetModeOn(today);
        var requestedDate = effectiveDate ?? earliestDate;
        if (!ModelState.IsValid || requestedDate < earliestDate)
        {
            ModelState.Remove(nameof(ClinicBookingChangeViewModel.EffectiveDate));
            ModelState.AddModelError(nameof(ClinicBookingChangeViewModel.EffectiveDate), localizer["ClinicBookingChangeInvalidDate"].Value);
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View(new ClinicBookingChangeViewModel(currentMode, earliestDate, requestedDate, Preview: null,
                settings.HasPendingChangeOn(today)));
        }

        var preview = await previewService.PreviewAsync(requestedDate, cancellationToken);
        var pending = settings.HasPendingChangeOn(today) || await operations.GetPendingAsync(cancellationToken) is not null;
        return View(new ClinicBookingChangeViewModel(currentMode, earliestDate, requestedDate, preview, pending));
    }

    [HttpPost]
    public async Task<IActionResult> SaveChange(
        [FromForm] DateOnly effectiveDate, [FromForm] ClinicBookingMode targetMode, [FromForm] bool confirmed,
        CancellationToken cancellationToken)
    {
        var minimumDate = ClinicBookingCalendar.Today.AddDays(1);
        if (effectiveDate < minimumDate || !ModelState.IsValid)
            return BadRequest(localizer["ClinicBookingChangeInvalidDate"].Value);
        if (!confirmed || targetMode is not (ClinicBookingMode.Queue or ClinicBookingMode.Timed))
            return BadRequest(localizer["ClinicBookingChangeConfirmationRequired"].Value);

        var result = await configuration.ScheduleChangeAsync(targetMode, effectiveDate, cancellationToken);
        if (result == ClinicBookingChangeResult.Saved)
        {
            TempData["ClinicBookingChangeSaved"] = true;
            return RedirectToAction(nameof(Index));
        }
        if (result == ClinicBookingChangeResult.NotConfigured || result == ClinicBookingChangeResult.PendingChange)
            return RedirectToAction(nameof(Index));

        var settings = await configuration.GetSettingsAsync(cancellationToken);
        if (settings is null)
            return RedirectToAction(nameof(Index));

        var today = ClinicBookingCalendar.Today;
        minimumDate = today.AddDays(1);
        var dateIsValid = effectiveDate >= minimumDate;
        var message = result switch
        {
            ClinicBookingChangeResult.BookingsFound => "ClinicBookingChangeBookingsFound",
            ClinicBookingChangeResult.InvalidDate => "ClinicBookingChangeInvalidDate",
            _ => "ClinicBookingChangeRecheck"
        };
        ModelState.AddModelError(string.Empty, localizer[message].Value);
        Response.StatusCode = StatusCodes.Status409Conflict;
        var preview = dateIsValid ? await previewService.PreviewAsync(effectiveDate, cancellationToken) : null;
        return View("PreviewChange", new ClinicBookingChangeViewModel(settings.GetModeOn(today), minimumDate,
            effectiveDate, preview, settings.HasPendingChangeOn(today)));
    }

    [HttpGet]
    public async Task<IActionResult> ExportChangePreview(DateOnly effectiveDate, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || effectiveDate <= ClinicBookingCalendar.Today)
            return BadRequest(localizer["ClinicBookingChangeInvalidDate"].Value);

        if (await configuration.GetModeAsync(cancellationToken) is null)
            return RedirectToAction(nameof(Index));

        var preview = await previewService.PreviewAsync(effectiveDate, cancellationToken);
        string[] columns = ["ClinicBookingChangeBookingId", "AppointmentDate", "Doctor", "Patient", "AppointmentStatus", "InvoiceStatus",
            "ClinicBookingChangeEligibility", "RefundDue"];
        var rows = preview.Rows.Select(row => new object?[]
        {
            row.AppointmentId, row.AppointmentDate, row.DoctorName, row.PatientName,
            localizer[row.AppointmentStatus.ToString()].Value,
            localizer[row.InvoiceStatus?.ToString() ?? "ClinicBookingChangeNoInvoice"].Value,
            localizer[row.CanCancel ? "ClinicBookingChangeEligible" : "ClinicBookingChangeProtected"].Value,
            row.ExpectedRefund
        }).ToList();

        return this.ExportTable("xlsx", new ExportTable(localizer["ClinicBookingChangePreview"].Value,
            $"booking-change-preview-{effectiveDate:yyyy-MM-dd}", columns.Select(key => localizer[key].Value).ToArray(), rows));
    }

    [HttpPost]
    public async Task<IActionResult> ReviewForcedChange(DateOnly effectiveDate, bool reviewed, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || !reviewed || effectiveDate <= ClinicBookingCalendar.Today || User.GetUserId() is not { } userId)
            return BadRequest(localizer["ClinicBookingForceReviewRequired"].Value);

        var settings = await configuration.GetSettingsAsync(cancellationToken);
        if (settings is null || settings.HasPendingChangeOn(ClinicBookingCalendar.Today) ||
            await operations.GetPendingAsync(cancellationToken) is not null)
            return RedirectToAction(nameof(Index));

        var preview = await previewService.PreviewAsync(effectiveDate, cancellationToken);
        if (preview.Rows.Count == 0 || preview.ProtectedCount > 0)
            return RedirectToAction(nameof(PreviewChange), new { effectiveDate = effectiveDate.ToString("yyyy-MM-dd") });

        var currentMode = settings.GetModeOn(ClinicBookingCalendar.Today);
        var targetMode = currentMode == ClinicBookingMode.Queue ? ClinicBookingMode.Timed : ClinicBookingMode.Queue;
        var proof = new ClinicBookingForceProof(Guid.NewGuid(), userId, effectiveDate, currentMode, targetMode,
            preview.Revision, preview.CancellableCount, preview.RefundCount, preview.ExpectedRefundTotal, DateTime.UtcNow.AddMinutes(15));
        return View("ReviewForcedChange", new ClinicBookingForceReviewViewModel(preview, targetMode,
            ForceProtector().Protect(JsonSerializer.Serialize(proof))));
    }

    [HttpPost]
    public async Task<IActionResult> ForceChange(string proof, string? reason, bool confirmed,
        [FromServices] IBackgroundJobClient backgroundJobs, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || !confirmed || string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500 ||
            string.IsNullOrWhiteSpace(proof))
            return BadRequest(localizer["ClinicBookingForceFinalRequired"].Value);

        ClinicBookingForceProof? confirmation;
        try
        {
            confirmation = JsonSerializer.Deserialize<ClinicBookingForceProof>(ForceProtector().Unprotect(proof));
        }
        catch (Exception exception) when (exception is CryptographicException or JsonException)
        {
            return BadRequest(localizer["ClinicBookingForceReviewRequired"].Value);
        }

        if (confirmation is null || confirmation.UserId != User.GetUserId() || confirmation.ExpiresAtUtc < DateTime.UtcNow)
            return BadRequest(localizer["ClinicBookingForceReviewRequired"].Value);

        var operation = new ClinicBookingForceOperation
        {
            Id = confirmation.Id,
            ConfirmedById = confirmation.UserId,
            ConfirmedAtUtc = DateTime.UtcNow,
            EffectiveDate = confirmation.EffectiveDate,
            CurrentMode = confirmation.CurrentMode,
            TargetMode = confirmation.TargetMode,
            Reason = reason.Trim(),
            PreviewRevision = confirmation.Revision,
            BookingCount = confirmation.BookingCount,
            RefundCount = confirmation.RefundCount,
            RefundTotal = confirmation.RefundTotal
        };
        if (!await operations.SubmitAsync(operation, cancellationToken))
        {
            TempData["ClinicBookingForceStale"] = true;
            return RedirectToAction(nameof(PreviewChange), new { effectiveDate = confirmation.EffectiveDate.ToString("yyyy-MM-dd") });
        }

        try
        {
            backgroundJobs.Enqueue<ClinicBookingForceWorker>(worker => worker.RunAsync(CancellationToken.None));
        }
        catch (BackgroundJobClientException)
        {
            // The recurring worker also reads the durable pending operation.
        }

        return RedirectToAction(nameof(ChangeOperation), new { id = operation.Id });
    }

    [HttpGet]
    public async Task<IActionResult> ChangeOperation(Guid id, CancellationToken cancellationToken)
    {
        var operation = await operations.GetAsync(id, cancellationToken);
        return operation is null ? NotFound() : View(operation);
    }

    private IDataProtector ForceProtector() => dataProtection.CreateProtector("Clinic.Booking.ForceChange.v1");

    private sealed record ClinicBookingForceProof(Guid Id, int UserId, DateOnly EffectiveDate,
        ClinicBookingMode CurrentMode, ClinicBookingMode TargetMode, string Revision,
        int BookingCount, int RefundCount, decimal RefundTotal, DateTime ExpiresAtUtc);

}
