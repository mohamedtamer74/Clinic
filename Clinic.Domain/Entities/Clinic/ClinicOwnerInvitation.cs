namespace Clinic.Domain.Entities;

public sealed class ClinicOwnerInvitation
{
    public int ClinicId { get; set; }
    public ClinicTenant Clinic { get; set; } = null!;
    public string OwnerName { get; set; } = null!;
    public string OwnerEmail { get; set; } = null!;
    public string? OwnerPhone { get; set; }
    public int IssuedByUserId { get; set; }
    public string TokenHash { get; set; } = null!;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? ActivatedAtUtc { get; set; }
    public byte[] Version { get; set; } = null!;
}
