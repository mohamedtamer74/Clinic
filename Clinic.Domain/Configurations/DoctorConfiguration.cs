using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.Property(d => d.ExaminationPrice)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(d => d.FollowUpPrice)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        // One User → One Doctor
        builder.HasOne(d => d.User)
            .WithOne(u => u.Doctor)
            .HasForeignKey<Doctor>(d => d.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // EntityBase audit FKs — explicit config to avoid ambiguity with UserId
        builder.HasOne(d => d.CreatedBy)
            .WithMany()
            .HasForeignKey(d => d.CreatedById)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(d => d.ModifiedUser)
            .WithMany()
            .HasForeignKey(d => d.ModifiedUserId)
            .OnDelete(DeleteBehavior.NoAction);

        // One Doctor → Many Schedules
        builder.HasMany(d => d.Schedules)
            .WithOne(s => s.Doctor)
            .HasForeignKey(s => s.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        // One Doctor → Many Appointments
        builder.HasMany(d => d.Appointments)
            .WithOne(a => a.Doctor)
            .HasForeignKey(a => new { a.ClinicId, a.DoctorId })
            .HasPrincipalKey(d => new { d.ClinicId, d.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // One Doctor → Many Visits
        builder.HasMany(d => d.Visits)
            .WithOne(v => v.Doctor)
            .HasForeignKey(v => v.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
