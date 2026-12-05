using System.ComponentModel.DataAnnotations;

namespace Clinic.Domain.Entities;

public class Appointment : EntityBase, Clinic.Domain.Interfaces.IClinicOwnedData
{
    public int ClinicId { get; set; }

    [ConcurrencyCheck]
    public Guid Version { get; set; } = Guid.NewGuid();

    public DateTime AppointmentDate { get; set; }
    public ClinicBookingMode BookingMode { get; set; } = ClinicBookingMode.Queue;
    public int? SlotDurationMinutes { get; set; }

    public int QueueNumber { get; set; }

    public AppointmentStatus Status { get; set; } 

    public AppointmentType Type { get; set; } 

    public DateTime? CheckInTime { get; set; }

    public bool CanChangeBooking => Visit == null && VisitId == null &&
        IsChangeableBookingStatus(Status);

    public static bool IsChangeableBookingStatus(AppointmentStatus status) =>
        status is AppointmentStatus.Booked or AppointmentStatus.Waiting or AppointmentStatus.Skipped or AppointmentStatus.AttendedNotSeen;

    public void CloseUnserved()
    {
        if (Status == AppointmentStatus.Booked || Status == AppointmentStatus.Waiting || Status == AppointmentStatus.Skipped)
            Status = CheckInTime.HasValue || Status != AppointmentStatus.Booked
                ? AppointmentStatus.AttendedNotSeen : AppointmentStatus.NoShow;
    }

    // Navigation
    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!; 

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public int? VisitId { get; set; }
    public Visit? Visit { get; set; }

    public int ContactId { get; set; }
    public Contact Contact { get; set; } = null!;

    public Invoice? Invoice { get; set; }
}
