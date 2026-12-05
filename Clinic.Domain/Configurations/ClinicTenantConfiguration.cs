using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public sealed class ClinicTenantConfiguration : IEntityTypeConfiguration<ClinicTenant>
{
    public void Configure(EntityTypeBuilder<ClinicTenant> builder)
    {
        builder.Property(c => c.Name).HasMaxLength(200).IsRequired();
        builder.Property(c => c.Slug).HasMaxLength(63).IsUnicode(false).IsRequired();
        builder.HasIndex(c => c.Slug).IsUnique();
        builder.HasData(new ClinicTenant { Id = ClinicTenant.LegacyClinicId, Name = "Clinic", Slug = ClinicTenant.LegacySlug });
    }
}
