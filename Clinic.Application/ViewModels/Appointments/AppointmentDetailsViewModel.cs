namespace Clinic.Application.ViewModels;

public class AppointmentDetailsViewModel
{
    // Appointment core
    public int Id { get; set; }
    public DateTime AppointmentDate { get; set; }
    public ClinicBookingMode BookingMode { get; set; }
    public int QueueNumber { get; set; }
    public DateTime? CheckInTime { get; set; }
    public AppointmentStatus Status { get; set; }
    public AppointmentType Type { get; set; }

    // Patient info
    public int PatientId { get; set; }
    public string PatientName { get; set; } = null!;
    public int PatientAge { get; set; }
    public Gender PatientGender { get; set; }
    public string PatientPhoneNumber { get; set; } = null!;

    // Doctor info
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = null!;
    public string? DoctorSpecialty { get; set; }

    // Invoice info
    public int? InvoiceId { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal? Discount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public decimal NetAmount => TotalAmount - (Discount ?? 0m);
    public decimal RefundDue => Math.Max(0m, PaidAmount - RefundedAmount -
        (Status == AppointmentStatus.Cancelled ? 0m : NetAmount));
    public InvoiceStatus? InvoiceStatus { get; set; }
    public bool HasFinancialActivity { get; set; }

    // Visit link
    public int? VisitId { get; set; }
}
