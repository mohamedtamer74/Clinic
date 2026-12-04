using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public class InvoiceAuditEntryConfiguration : IEntityTypeConfiguration<InvoiceAuditEntry>
{
    public void Configure(EntityTypeBuilder<InvoiceAuditEntry> builder)
    {
        builder.ToTable("InvoiceAuditEntries");
        builder.Property(entry => entry.PreviousAmount).HasPrecision(18, 2);
        builder.Property(entry => entry.TotalAmount).HasPrecision(18, 2);
        builder.Property(entry => entry.Discount).HasPrecision(18, 2);
        builder.Property(entry => entry.PaidAmount).HasPrecision(18, 2);
        builder.Property(entry => entry.RefundedAmount).HasPrecision(18, 2);
    }
}
