using System.Data;
using Clinic.Application.Services;
using Clinic.Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace Clinic.Infrastructure.DataConfig;

public sealed class ClinicBookingForceOperations(
    ApplicationDbContext dbContext,
    IClinicBookingScope clinicScope,
    ClinicBookingChangePreviewService previewService,
    ILogger<ClinicBookingForceOperations> logger) : IClinicBookingForceOperations
{
    private IQueryable<ClinicBookingForceOperation> ClinicOperations =>
        dbContext.ClinicBookingForceOperations.Where(operation => operation.ClinicId == clinicScope.ClinicId);

    private Task<ClinicBookingSettings?> GetClinicSettingsAsync(CancellationToken cancellationToken) =>
        dbContext.ClinicBookingSettings.SingleOrDefaultAsync(row => row.Id == clinicScope.ClinicId, cancellationToken);

    public Task<ClinicBookingForceOperation?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        ClinicOperations.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, cancellationToken);

    public Task<ClinicBookingForceOperation?> GetPendingAsync(CancellationToken cancellationToken) =>
        ClinicOperations.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Status == ClinicBookingForceStatus.Pending, cancellationToken);

    public Task<ClinicBookingForceOperation?> GetLatestAsync(CancellationToken cancellationToken) =>
        ClinicOperations.AsNoTracking()
            .OrderByDescending(row => row.ConfirmedAtUtc).FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> SubmitAsync(ClinicBookingForceOperation operation, CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            if (await GetAsync(operation.Id, cancellationToken) is not null)
                return true;

            var settings = await GetClinicSettingsAsync(cancellationToken);
            if (!CanApply(settings, operation) || await GetPendingAsync(cancellationToken) is not null)
                return false;

            var preview = await previewService.PreviewAsync(operation.EffectiveDate, cancellationToken);
            if (!MatchesPreview(operation, preview))
                return false;

            operation.ClinicId = clinicScope.ClinicId;
            dbContext.ClinicBookingForceOperations.Add(operation);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 or 1205 })
        {
            dbContext.ChangeTracker.Clear();
            return await GetAsync(operation.Id, cancellationToken) is not null;
        }
        catch (SqlException exception) when (exception.Number == 1205)
        {
            return false;
        }
    }

    public async Task RunPendingAsync(CancellationToken cancellationToken)
    {
        Guid? operationId = null;
        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var settings = await GetClinicSettingsAsync(cancellationToken);
            var operation = await ClinicOperations.SingleOrDefaultAsync(
                row => row.Status == ClinicBookingForceStatus.Pending, cancellationToken);
            if (operation is null)
                return;

            operationId = operation.Id;
            var preview = await previewService.PreviewAsync(operation.EffectiveDate, cancellationToken);
            if (!CanApply(settings, operation) || !MatchesPreview(operation, preview))
            {
                operation.Status = ClinicBookingForceStatus.NeedsReview;
            }
            else
            {
                var appointments = await previewService.ActiveBookingsFrom(operation.EffectiveDate)
                    .Include(appointment => appointment.Invoice).Include(appointment => appointment.Visit)
                    .ToListAsync(cancellationToken);
                foreach (var appointment in appointments)
                {
                    if (!appointment.CanChangeBooking)
                        throw new InvalidOperationException("A confirmed appointment is no longer cancellable.");

                    appointment.Invoice?.RequestCancellation(operation.ConfirmedById);
                    appointment.Status = AppointmentStatus.Cancelled;
                    appointment.SetLastUpdatedOn(operation.ConfirmedById);
                }

                settings!.ScheduleChange(operation.TargetMode, operation.EffectiveDate, ClinicBookingCalendar.Today);
                operation.Status = ClinicBookingForceStatus.Completed;
            }

            operation.FinishedAtUtc = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception exception) when (operationId.HasValue && !cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Could not apply clinic booking change {OperationId}", operationId);
            dbContext.ChangeTracker.Clear();
            await ClinicOperations
                .Where(row => row.Id == operationId && row.Status == ClinicBookingForceStatus.Pending)
                .ExecuteUpdateAsync(updates => updates
                    .SetProperty(row => row.Status, ClinicBookingForceStatus.Failed)
                    .SetProperty(row => row.FinishedAtUtc, DateTime.UtcNow), cancellationToken);
        }
    }

    private static bool MatchesPreview(ClinicBookingForceOperation operation, Clinic.Application.ViewModels.ClinicBookingChangePreview preview) =>
        preview.Rows.Count > 0 && preview.ProtectedCount == 0 && preview.Revision == operation.PreviewRevision;

    private static bool CanApply(ClinicBookingSettings? settings, ClinicBookingForceOperation operation)
    {
        var today = ClinicBookingCalendar.Today;
        return settings is not null && operation.EffectiveDate > today && !settings.HasPendingChangeOn(today) &&
            settings.GetModeOn(today) == operation.CurrentMode && operation.TargetMode != operation.CurrentMode &&
            operation.TargetMode is ClinicBookingMode.Queue or ClinicBookingMode.Timed;
    }
}
