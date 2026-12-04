namespace Clinic.Application.FormViewModels;

public class AppointmentViewModel : IEntityDto
{
    public int? Id { get; set; }
    public string PatientName { get; set; } = null!;
    public string PhoneNumber { get; set; } = null!;
    public string DoctorName { get; set; } = null!;
    public int DoctorId { get; set; }
    public bool CanCheckIn { get; set; }
    public DateTime AppointmentDate { get; set; }
    public ClinicBookingMode BookingMode { get; set; }
    public int QueueNumber { get; set; }
    public string? BookingReference { get; set; }
    public DateTime? CheckInTime { get; set; }
    public AppointmentStatus Status { get; set; }
    public AppointmentType Type { get; set; }
    public InvoiceStatus? InvoiceStatus { get; set; }
    public int? InvoiceId { get; set; }
    public string LastAction { get; set; } = null!;
}
