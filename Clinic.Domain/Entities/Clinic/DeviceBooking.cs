using System.ComponentModel.DataAnnotations;

namespace Clinic.Domain.Entities;

public sealed class DeviceBooking : EntityBase
{
    [ConcurrencyCheck]
    public Guid Version { get; set; } = Guid.NewGuid();
    public int DeviceId { get; set; }
    public ClinicDevice Device { get; set; } = null!;
    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    public int? VisitId { get; set; }
    public Visit? Visit { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public int? ActualMinutes { get; set; }
    public DeviceBookingStatus Status { get; set; } = DeviceBookingStatus.Confirmed;
    public Invoice? Invoice { get; set; }
    public ICollection<DeviceSessionLine> ServiceLines { get; } = new List<DeviceSessionLine>();
}
