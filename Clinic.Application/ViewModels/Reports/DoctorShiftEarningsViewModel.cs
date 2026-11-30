
namespace Clinic.Application.ViewModels.Reports;

public class DoctorShiftEarningsViewModel
{
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = null!;
    public DateTime ReportDate { get; set; }
    public TimeSpan? ShiftStartTime { get; set; }
    public TimeSpan? ShiftEndTime { get; set; }
    public int TotalAppointments { get; set; }
    public int CompletedAppointments { get; set; }
    public decimal TotalEarnings { get; set; }
}
