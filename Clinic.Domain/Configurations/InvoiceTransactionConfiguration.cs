using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public class InvoiceTransactionConfiguration : IEntityTypeConfiguration<InvoiceTransaction>
{
    public void Configure(EntityTypeBuilder<InvoiceTransaction> builder)
    {
        builder.Property(t => t.Amount).HasColumnType("decimal(18,2)");
        builder.HasOne(t => t.Invoice).WithMany(i => i.Transactions)
            .HasForeignKey(t => t.InvoiceId).OnDelete(DeleteBehavior.Restrict);
    }
}
