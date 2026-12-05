using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.HasIndex(a => new { a.DoctorId, a.AppointmentDate });
        builder.Property(a => a.BookingMode).HasDefaultValue(ClinicBookingMode.Queue);
        builder.HasIndex(a => new { a.DoctorId, a.AppointmentDate }, "IX_Appointments_ActiveTimedSlot")
            .IsUnique().HasFilter($"[BookingMode] = {(int)ClinicBookingMode.Timed} AND [Status] <> {(int)AppointmentStatus.Cancelled} AND [LastAction] <> N'D'");
        builder.ToTable(table => table.HasCheckConstraint("CK_Appointments_BookingSlot",
            $"([BookingMode] = {(int)ClinicBookingMode.Queue} AND [SlotDurationMinutes] IS NULL) OR " +
            $"([BookingMode] = {(int)ClinicBookingMode.Timed} AND [SlotDurationMinutes] IS NOT NULL AND [SlotDurationMinutes] > 0 AND [SlotDurationMinutes] <= 1440)"));
        // One Patient → Many Appointments
        builder.HasOne(a => a.Patient)
            .WithMany(p => p.Appointments)
            .HasForeignKey(a => new { a.ClinicId, a.PatientId })
            .HasPrincipalKey(p => new { p.ClinicId, p.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Contact).WithMany()
            .HasForeignKey(a => new { a.ClinicId, a.ContactId })
            .HasPrincipalKey(c => new { c.ClinicId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // One Appointment → One Visit (optional)
        builder.HasOne(a => a.Visit)
            .WithOne(v => v.Appointment)
            .HasForeignKey<Visit>(v => v.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // One Appointment → One Invoice (optional)
        builder.HasOne(a => a.Invoice)
            .WithOne(i => i.Appointment)
            .HasForeignKey<Invoice>(i => i.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
