using Clinic.Application.Services;
using Clinic.Domain.Enums;
using Microsoft.Data.SqlClient;

namespace Clinic.Infrastructure.DataConfig;

public sealed class ClinicBookingConfiguration(ApplicationDbContext dbContext) : IClinicBookingConfiguration
{
    public Task<ClinicBookingMode?> GetModeAsync(CancellationToken cancellationToken) => dbContext.ClinicBookingSettings
        .Where(settings => settings.Id == ClinicBookingSettings.ClinicId)
        .Select(settings => (ClinicBookingMode?)settings.Mode)
        .SingleOrDefaultAsync(cancellationToken);

    public async Task<ClinicBookingMode> InitializeAsync(ClinicBookingMode mode, CancellationToken cancellationToken)
    {
        if (await GetModeAsync(cancellationToken) is { } currentMode)
            return currentMode;

        var settings = new ClinicBookingSettings(mode);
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
}
