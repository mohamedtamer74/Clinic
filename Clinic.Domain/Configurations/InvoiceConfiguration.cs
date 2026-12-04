using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.Property(i => i.Discount).HasColumnType("decimal(18,2)");
        builder.Property(i => i.PaidAmount).HasColumnType("decimal(18,2)");
        builder.Property(i => i.RefundedAmount).HasColumnType("decimal(18,2)");
        builder.Property(i => i.TotalAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        // One Patient → Many Invoices
        builder.HasOne(i => i.Patient)
            .WithMany(p => p.Invoices)
            .HasForeignKey(i => i.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(i => i.AuditEntries)
            .WithOne()
            .HasForeignKey(entry => entry.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(invoice => invoice.DeviceBooking).WithOne(booking => booking.Invoice)
            .HasForeignKey<Invoice>(invoice => invoice.DeviceBookingId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table => table.HasCheckConstraint("CK_Invoices_SingleSource",
            "([AppointmentId] IS NOT NULL AND [DeviceBookingId] IS NULL) OR ([AppointmentId] IS NULL AND [DeviceBookingId] IS NOT NULL)"));
    }
}
