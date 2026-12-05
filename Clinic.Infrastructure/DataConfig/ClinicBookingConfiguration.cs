using System.Data;
using Clinic.Application.Services;
using Clinic.Domain.Enums;
using Microsoft.Data.SqlClient;

namespace Clinic.Infrastructure.DataConfig;

public sealed class ClinicBookingConfiguration(
    ApplicationDbContext dbContext,
    IClinicBookingScope clinicScope,
    ClinicBookingChangePreviewService previewService) : IClinicBookingConfiguration
{
    private IQueryable<ClinicBookingSettings> ClinicSettings =>
        dbContext.ClinicBookingSettings.Where(settings => settings.Id == clinicScope.ClinicId);

    public Task<ClinicBookingSettings?> GetSettingsAsync(CancellationToken cancellationToken) =>
        ClinicSettings.AsNoTracking().SingleOrDefaultAsync(cancellationToken);

    public async Task<ClinicBookingMode?> GetModeAsync(CancellationToken cancellationToken) =>
        (await GetSettingsAsync(cancellationToken))?.GetModeOn(ClinicBookingCalendar.Today);

    public async Task<ClinicBookingMode> InitializeAsync(ClinicBookingMode mode, CancellationToken cancellationToken)
    {
        if (await GetModeAsync(cancellationToken) is { } currentMode)
            return currentMode;

        var settings = new ClinicBookingSettings(clinicScope.ClinicId, mode);
        dbContext.ClinicBookingSettings.Add(settings);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2627 or 2601 })
        {
            dbContext.Entry(settings).State = EntityState.Detached;
            if (await GetModeAsync(cancellationToken) is { } savedMode)
                return savedMode;

            throw;
        }

        return mode;
    }

    public async Task<ClinicBookingChangeResult> ScheduleChangeAsync(
        ClinicBookingMode targetMode, DateOnly effectiveDate, CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var today = ClinicBookingCalendar.Today;
            if (effectiveDate <= today)
                return ClinicBookingChangeResult.InvalidDate;

            var settings = await ClinicSettings.SingleOrDefaultAsync(cancellationToken);
            if (settings is null)
                return ClinicBookingChangeResult.NotConfigured;

            if (await dbContext.ClinicBookingForceOperations.AnyAsync(
                operation => operation.ClinicId == clinicScope.ClinicId && operation.Status == ClinicBookingForceStatus.Pending,
                cancellationToken))
                return ClinicBookingChangeResult.PendingChange;

            if (settings.HasPendingChangeOn(today))
            {
                return settings.ScheduledEffectiveDate == effectiveDate && settings.ScheduledMode == targetMode
                    ? ClinicBookingChangeResult.Saved : ClinicBookingChangeResult.PendingChange;
            }

            if (targetMode == settings.GetModeOn(today) || targetMode is not (ClinicBookingMode.Queue or ClinicBookingMode.Timed))
                return ClinicBookingChangeResult.ConfigurationChanged;

            if (await previewService.HasActiveBookingsAsync(effectiveDate, cancellationToken))
                return ClinicBookingChangeResult.BookingsFound;

            if (effectiveDate <= ClinicBookingCalendar.Today)
                return ClinicBookingChangeResult.InvalidDate;

            settings.ScheduleChange(targetMode, effectiveDate, today);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ClinicBookingChangeResult.Saved;
        }
        catch (SqlException exception) when (exception.Number == 1205)
        {
            return ClinicBookingChangeResult.ConfigurationChanged;
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 1205 })
        {
            dbContext.ChangeTracker.Clear();
            return ClinicBookingChangeResult.ConfigurationChanged;
        }
    }
}
