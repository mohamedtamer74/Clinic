
namespace Clinic.Application.ViewModels.Reports;

public class InvoiceReportViewModel
{
    public int Id { get; set; }
    public DateTime CreateDate { get; set; }
    public string PatientName { get; set; } = null!;
    public string DoctorName { get; set; } = null!;
    public decimal TotalAmount { get; set; }
    public decimal? Discount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public decimal CashHeld => PaidAmount - RefundedAmount;
    public decimal NetAmount => TotalAmount - (Discount ?? 0);
    public string Status { get; set; } = null!;
}
