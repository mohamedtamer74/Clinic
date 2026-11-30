namespace Clinic.Domain.Entities;

public enum InvoiceTransactionType
{
    Payment = 1,
    Refund = 2
}

public class InvoiceTransaction : EntityBase
{
    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public InvoiceTransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public bool IsOpeningBalance { get; set; }
}
