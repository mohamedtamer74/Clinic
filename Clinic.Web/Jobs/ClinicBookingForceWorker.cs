using Hangfire;

namespace Clinic.Web.Jobs;

public sealed class ClinicBookingForceWorker(IClinicBookingForceOperations operations)
{
    [DisableConcurrentExecution(60)]
    public Task RunAsync(CancellationToken cancellationToken) => operations.RunPendingAsync(cancellationToken);
}
