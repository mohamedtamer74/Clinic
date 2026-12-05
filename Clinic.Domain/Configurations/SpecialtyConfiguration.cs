using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public class SpecialtyConfiguration : IEntityTypeConfiguration<Specialty>
{
    public void Configure(EntityTypeBuilder<Specialty> builder)
    {
        // One Specialty → Many Doctors
        builder.HasMany(s => s.Doctors)
            .WithOne(d => d.Specialty)
            .HasForeignKey(d => new { d.ClinicId, d.SpecialtyId })
            .HasPrincipalKey(s => new { s.ClinicId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
