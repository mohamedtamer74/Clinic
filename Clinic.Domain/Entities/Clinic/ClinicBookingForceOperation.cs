namespace Clinic.Domain.Entities;

public enum ClinicBookingForceStatus
{
    Pending = 0,
    Completed = 1,
    NeedsReview = 2,
    Failed = 3
}

public sealed class ClinicBookingForceOperation
{
    public Guid Id { get; init; }
    public int ClinicId { get; set; }
    public int ConfirmedById { get; init; }
    public DateTime ConfirmedAtUtc { get; init; }
    public DateOnly EffectiveDate { get; init; }
    public ClinicBookingMode CurrentMode { get; init; }
    public ClinicBookingMode TargetMode { get; init; }
    public string Reason { get; init; } = string.Empty;
    public string PreviewRevision { get; init; } = string.Empty;
    public int BookingCount { get; init; }
    public int RefundCount { get; init; }
    public decimal RefundTotal { get; init; }
    public ClinicBookingForceStatus Status { get; set; }
    public DateTime? FinishedAtUtc { get; set; }
}
