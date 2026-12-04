
namespace Clinic.Application.Services;

public interface IDashboardService
{
    Task<DashboardViewModel> GetDashboardDataAsync(int? doctorId = null, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default);
}
