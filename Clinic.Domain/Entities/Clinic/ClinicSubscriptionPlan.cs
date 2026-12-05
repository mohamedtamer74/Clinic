namespace Clinic.Domain.Entities;

public sealed class ClinicSubscriptionPlan
{
    public int Id { get; set; }
    public int CurrentRevision { get; set; }
    public bool IsPublic { get; set; }
    public byte[] Version { get; set; } = null!;
}
