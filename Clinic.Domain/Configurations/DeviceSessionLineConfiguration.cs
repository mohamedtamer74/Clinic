using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public sealed class DeviceSessionLineConfiguration : IEntityTypeConfiguration<DeviceSessionLine>
{
    public void Configure(EntityTypeBuilder<DeviceSessionLine> builder)
    {
        builder.Property(line => line.ServiceName).HasMaxLength(120);
        builder.Property(line => line.UnitPrice).HasPrecision(18, 2);
        builder.HasIndex(line => new { line.DeviceBookingId, line.BillableServiceId }).IsUnique();
        builder.HasOne<DeviceBooking>().WithMany(booking => booking.ServiceLines)
            .HasForeignKey(line => line.DeviceBookingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(line => line.BillableService).WithMany()
            .HasForeignKey(line => line.BillableServiceId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table => table.HasCheckConstraint("CK_DeviceSessionLines_QuantityAndPrice",
            "[Quantity] BETWEEN 1 AND 10000 AND [UnitPrice] >= 0"));
    }
}
