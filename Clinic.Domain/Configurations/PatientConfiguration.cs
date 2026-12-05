using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.HasOne<ClinicTenant>().WithMany().HasForeignKey(p => p.ClinicId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(p => p.Contact).WithMany(c => c.Patients)
            .HasForeignKey(p => new { p.ClinicId, p.ContactId })
            .HasPrincipalKey(c => new { c.ClinicId, c.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
