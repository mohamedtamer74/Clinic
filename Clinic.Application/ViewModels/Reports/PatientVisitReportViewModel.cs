
namespace Clinic.Application.ViewModels.Reports;

public class PatientVisitReportViewModel
{
    public int PatientId { get; set; }
    public string PatientName { get; set; } = null!;
    public int TotalVisits { get; set; }
    public decimal TotalSpent { get; set; }
    public DateTime? LastVisitDate { get; set; }
}
