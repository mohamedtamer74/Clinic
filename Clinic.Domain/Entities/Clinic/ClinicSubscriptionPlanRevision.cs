namespace Clinic.Domain.Entities;

public sealed class ClinicSubscriptionPlanRevision
{
    public int Id { get; set; }
    public int PlanId { get; set; }
    public ClinicSubscriptionPlan Plan { get; set; } = null!;
    public int Revision { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string? EnglishName { get; set; }
    public string? EnglishDescription { get; set; }
    public decimal Price { get; set; }
    public ClinicPlanPeriod Period { get; set; }
    public ClinicPlanModule Modules { get; set; }
    public int GraceDays { get; set; }
}
