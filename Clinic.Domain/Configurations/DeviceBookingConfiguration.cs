using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public sealed class DeviceBookingConfiguration : IEntityTypeConfiguration<DeviceBooking>
{
    public void Configure(EntityTypeBuilder<DeviceBooking> builder)
    {
        builder.HasIndex(booking => new { booking.DeviceId, booking.StartsAt });
        builder.HasIndex(booking => new { booking.DeviceId, booking.StartsAt }, "IX_DeviceBookings_ReservedStart")
            .IsUnique().HasFilter($"[Status] <> {(int)DeviceBookingStatus.Cancelled} AND [LastAction] <> N'D'");
        builder.ToTable(table => table.HasCheckConstraint("CK_DeviceBookings_Time",
            "[EndsAt] > [StartsAt] AND [EndsAt] <= DATEADD(day, 1, CONVERT(datetime2, CONVERT(date, [StartsAt]))) AND [Status] BETWEEN 1 AND 4 AND ([ActualMinutes] IS NULL OR [ActualMinutes] BETWEEN 1 AND 1440)"));
        builder.HasOne(booking => booking.Device).WithMany().HasForeignKey(booking => booking.DeviceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(booking => booking.Patient).WithMany().HasForeignKey(booking => booking.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(booking => booking.Visit).WithMany().HasForeignKey(booking => booking.VisitId).OnDelete(DeleteBehavior.Restrict);
    }
}
