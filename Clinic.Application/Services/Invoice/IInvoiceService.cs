namespace Clinic.Application.Services;

public record InvoiceActionResult(bool Success, string? Error = null, int DoctorId = 0);

public interface IInvoiceService
{
    Task<InvoiceActionResult> PayAndCheckInAsync(int invoiceId, int? userId);
    Task<InvoiceActionResult> CheckInWithoutInvoiceAsync(int appointmentId, int? userId, CancellationToken cancellationToken);
    Task<InvoiceActionResult> ConfirmRefundAsync(int invoiceId, Guid version, int? userId);
}
