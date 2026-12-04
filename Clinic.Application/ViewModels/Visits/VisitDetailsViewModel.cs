namespace Clinic.Application.ViewModels;

public class VisitDetailsViewModel
{
    // Visit core
    public int Id { get; set; }
    public DateTime VisitDate { get; set; }
    public string? Diagnosis { get; set; }
    public string? Notes { get; set; }

    // Patient info
    public int PatientId { get; set; }
    public string PatientName { get; set; } = null!;
    public int PatientAge { get; set; }
    public Gender PatientGender { get; set; }
    public string PatientPhoneNumber { get; set; } = null!;

    // Doctor info
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = null!;

    // FollowUp
    public int? FollowUpAllowedDays { get; set; }

    // Prescription
    public int? PrescriptionId { get; set; }
    public IList<VisitPrescriptionItemViewModel> PrescriptionItems { get; set; } = [];

    // Invoice (from Appointment)
    public decimal? InvoiceAmount { get; set; }
    public decimal? InvoiceDiscount { get; set; }
    public InvoiceStatus? InvoiceStatus { get; set; }

    // Navigation
    public int AppointmentId { get; set; }
    public List<VisitDeviceSession> DeviceSessions { get; set; } = [];
}

public sealed record VisitDeviceSession(int Id, string DeviceName, DateTime StartsAt, DateTime EndsAt,
    DeviceBookingStatus Status, int? InvoiceId);

public class VisitPrescriptionItemViewModel
{
    public string MedicineName { get; set; } = null!;
    public string Dosage { get; set; } = null!;
    public string Duration { get; set; } = null!;
    public string? Notes { get; set; }
}
