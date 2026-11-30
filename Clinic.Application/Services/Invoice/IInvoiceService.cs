namespace Clinic.Application.Services;

public record InvoiceActionResult(bool Success, string? Error = null, int DoctorId = 0);

public interface IInvoiceService
{
    Task<InvoiceActionResult> PayAndCheckInAsync(int invoiceId, int? userId);
    Task<InvoiceActionResult> ConfirmRefundAsync(int invoiceId, Guid version, int? userId);
}
