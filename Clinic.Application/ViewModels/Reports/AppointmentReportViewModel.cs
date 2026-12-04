
namespace Clinic.Application.ViewModels.Reports;

public class AppointmentReportViewModel
{
    public int Id { get; set; }
    public DateTime AppointmentDate { get; set; }
    public ClinicBookingMode BookingMode { get; set; }
    public int QueueNumber { get; set; }
    public string Status { get; set; } = null!;
    public string Type { get; set; } = null!;
    public string PatientName { get; set; } = null!;
    public string DoctorName { get; set; } = null!;
    public DateTime? CheckInTime { get; set; }
}
