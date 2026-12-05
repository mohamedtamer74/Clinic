namespace Clinic.Domain.Entities;

public sealed class ClinicSubscription
{
    public int ClinicId { get; set; }
    public ClinicTenant Clinic { get; set; } = null!;
    public int PlanRevisionId { get; set; }
    public ClinicSubscriptionPlanRevision PlanRevision { get; set; } = null!;
    public int ApprovedByUserId { get; set; }
    public DateOnly StartsOn { get; set; }
    public DateOnly EndsOnExclusive { get; set; }
}
