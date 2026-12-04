namespace Clinic.Application.Services;

public interface IClinicBookingConfiguration
{
    Task<ClinicBookingMode?> GetModeAsync(CancellationToken cancellationToken);
    Task<ClinicBookingMode> InitializeAsync(ClinicBookingMode mode, CancellationToken cancellationToken);
}
