namespace Clinic.Application.Services;

public interface IClinicBookingConfiguration
{
    Task<ClinicBookingSettings?> GetSettingsAsync(CancellationToken cancellationToken);
    Task<ClinicBookingMode?> GetModeAsync(CancellationToken cancellationToken);
    Task<ClinicBookingMode> InitializeAsync(ClinicBookingMode mode, CancellationToken cancellationToken);
    Task<ClinicBookingChangeResult> ScheduleChangeAsync(ClinicBookingMode targetMode, DateOnly effectiveDate, CancellationToken cancellationToken);
}

public enum ClinicBookingChangeResult
{
    Saved,
    NotConfigured,
    InvalidDate,
    BookingsFound,
    PendingChange,
    ConfigurationChanged
}
