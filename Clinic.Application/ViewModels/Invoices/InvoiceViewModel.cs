
namespace Clinic.Application.FormViewModels;

public class InvoiceViewModel : IEntityDto
{
    public int? Id { get; set; }
    public string PatientName { get; set; } = null!;
    public string DoctorName { get; set; } = null!;
    public string? DeviceName { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal? Discount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public decimal NetAmount => TotalAmount - (Discount ?? 0m);
    public decimal RefundDue => Math.Max(0m, PaidAmount - RefundedAmount -
        (AppointmentStatus == Clinic.Domain.Enums.AppointmentStatus.Cancelled ||
         DeviceStatus == DeviceBookingStatus.Cancelled ? 0m : NetAmount));
    public InvoiceStatus Status { get; set; }
    public DateTime CreatedOn { get; set; }
    public AppointmentStatus? AppointmentStatus { get; set; }
    public DeviceBookingStatus? DeviceStatus { get; set; }
    public DateTime AppointmentDate { get; set; }
    public int DoctorId { get; set; }
    public DateTime? CheckInTime { get; set; }
    public bool CanCheckIn { get; set; }
    public bool HasFinancialActivity { get; set; }
}
