using Clinic.Domain.Enums;

namespace Clinic.Application.Services;

public enum ClinicModuleAccess { None, ReadOnly, Full }

public enum ClinicSubscriptionState { Scheduled, Active, Grace, Expired }

public sealed record ClinicSubscriptionStatus(string PlanName, DateOnly StartsOn, DateOnly EndsOnExclusive,
    ClinicSubscriptionState State);

public interface IClinicSubscriptionAccess
{
    Task<ClinicModuleAccess> GetAsync(ClinicPlanModule module, CancellationToken cancellationToken = default);
    Task<ClinicSubscriptionStatus?> GetStatusAsync(CancellationToken cancellationToken = default);
}
