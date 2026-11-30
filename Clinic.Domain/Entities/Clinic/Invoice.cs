using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Clinic.Domain.Entities;

public class Invoice : EntityBase
{
    [ConcurrencyCheck]
    public Guid Version { get; set; } = Guid.NewGuid();

    public decimal PaidAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public ICollection<InvoiceTransaction> Transactions { get; set; } = new List<InvoiceTransaction>();

    [NotMapped]
    public decimal NetAmount => TotalAmount - (Discount ?? 0m);

    [NotMapped]
    public decimal CashHeld => PaidAmount - RefundedAmount;

    [NotMapped]
    public decimal RefundDue => Math.Max(0m, CashHeld -
        (Appointment?.Status == AppointmentStatus.Cancelled ? 0m : NetAmount));

    public void ApplyDiscount(decimal discount)
    {
        if (discount < 0 || discount > TotalAmount || decimal.Round(discount, 2) != discount)
            throw new ArgumentOutOfRangeException(nameof(discount));
        Discount = discount;
        RefreshStatus();
    }

    public void RecordPayment(int? userId)
    {
        if (Status != InvoiceStatus.Unpaid || CashHeld > NetAmount || NetAmount < 0)
            throw new InvalidOperationException("Invoice cannot be paid in its current state.");
        var amount = NetAmount - CashHeld;
        PaidAmount += amount;
        AddTransaction(InvoiceTransactionType.Payment, amount, userId);
        Status = InvoiceStatus.Paid;
        SetLastUpdatedOn(userId);
    }

    public void RequestCancellation(int? userId)
    {
        Appointment.Status = AppointmentStatus.Cancelled;
        Status = CashHeld > 0 ? InvoiceStatus.RefundPending
            : PaidAmount > 0 || Status == InvoiceStatus.Paid ? InvoiceStatus.Refunded : InvoiceStatus.Unpaid;
        SetLastUpdatedOn(userId);
    }

    public void RefreshStatus()
    {
        Status = RefundDue > 0 ? InvoiceStatus.RefundPending
            : Appointment?.Status == AppointmentStatus.Cancelled && PaidAmount > 0 ? InvoiceStatus.Refunded
            : CashHeld >= NetAmount && (PaidAmount > 0 || NetAmount == 0) ? InvoiceStatus.Paid : InvoiceStatus.Unpaid;
    }

    public void RecordRefund(int? userId)
    {
        var amount = RefundDue;
        if (Status != InvoiceStatus.RefundPending || amount <= 0)
            throw new InvalidOperationException("No refund is due.");
        RefundedAmount += amount;
        AddTransaction(InvoiceTransactionType.Refund, amount, userId);
        Status = Appointment.Status == AppointmentStatus.Cancelled ? InvoiceStatus.Refunded : InvoiceStatus.Paid;
        SetLastUpdatedOn(userId);
    }

    private void AddTransaction(InvoiceTransactionType type, decimal amount, int? userId)
    {
        var transaction = new InvoiceTransaction { Type = type, Amount = amount };
        transaction.SetCreatedOn(userId);
        Transactions.Add(transaction);
    }

    public decimal TotalAmount { get; set; } // Gross charge before the cash discount.
    
    public decimal? Discount { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Unpaid;

    // Navigation
    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;
}
