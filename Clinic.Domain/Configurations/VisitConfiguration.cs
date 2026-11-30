using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public class VisitConfiguration : IEntityTypeConfiguration<Visit>
{
    public void Configure(EntityTypeBuilder<Visit> builder)
    {
        // One Patient → Many Visits
        builder.HasOne(v => v.Patient)
            .WithMany(p => p.Visits)
            .HasForeignKey(v => v.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        // One Visit → One Prescription (optional)
        builder.HasOne(v => v.Prescription)
            .WithOne(p => p.Visit)
            .HasForeignKey<Prescription>(p => p.VisitId)
            .OnDelete(DeleteBehavior.Cascade);

        // One Visit → One FollowUp (optional)
        builder.HasOne(v => v.FollowUp)
            .WithOne(f => f.Visit)
            .HasForeignKey<FollowUp>(f => f.VisitId)
            .OnDelete(DeleteBehavior.Cascade);

    }
}
