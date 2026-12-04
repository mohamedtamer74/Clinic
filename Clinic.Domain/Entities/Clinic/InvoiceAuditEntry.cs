namespace Clinic.Domain.Entities;

public enum InvoiceAuditAction
{
    InvoiceIssued = 1,
    InvoiceRepriced = 2,
    InvoiceDiscountChanged = 3,
    InvoicePaymentRecorded = 4,
    InvoiceCancellationRequested = 5,
    InvoiceRefundRecorded = 6
}

public class InvoiceAuditEntry
{
    private InvoiceAuditEntry() { }

    internal InvoiceAuditEntry(Invoice invoice, InvoiceAuditAction action, int? actorId, decimal? previousAmount)
    {
        Action = action;
        ActorId = actorId;
        RecordedAtUtc = DateTime.UtcNow;
        PreviousAmount = previousAmount;
        TotalAmount = invoice.TotalAmount;
        Discount = invoice.Discount;
        PaidAmount = invoice.PaidAmount;
        RefundedAmount = invoice.RefundedAmount;
        Status = invoice.Status;
    }

    public long Id { get; private set; }
    public int InvoiceId { get; private set; }
    public InvoiceAuditAction Action { get; private set; }
    public int? ActorId { get; private set; }
    public DateTime RecordedAtUtc { get; private set; }
    public decimal? PreviousAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal? Discount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public decimal RefundedAmount { get; private set; }
    public InvoiceStatus Status { get; private set; }
}
