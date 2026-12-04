namespace Clinic.Application.Services;

public interface IClinicBookingForceOperations
{
    Task<ClinicBookingForceOperation?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<ClinicBookingForceOperation?> GetPendingAsync(CancellationToken cancellationToken);
    Task<ClinicBookingForceOperation?> GetLatestAsync(CancellationToken cancellationToken);
    Task<bool> SubmitAsync(ClinicBookingForceOperation operation, CancellationToken cancellationToken);
    Task RunPendingAsync(CancellationToken cancellationToken);
}
