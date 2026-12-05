namespace Clinic.Domain.Entities;

public sealed class ClinicCreationRequest
{
    public int Id { get; set; }
    public string ClinicName { get; set; } = null!;
    public string OwnerName { get; set; } = null!;
    public string OwnerEmail { get; set; } = null!;
    public string? OwnerPhone { get; set; }
    public DateTime SubmittedAtUtc { get; set; }
    public int? RequestedPlanRevisionId { get; set; }
    public ClinicSubscriptionPlanRevision? RequestedPlanRevision { get; set; }
    public int? ApprovedClinicId { get; set; }
    public ClinicTenant? ApprovedClinic { get; set; }
    public int? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public byte[] Version { get; set; } = null!;
}
