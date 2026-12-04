using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public sealed class ClinicDeviceConfiguration : IEntityTypeConfiguration<ClinicDevice>
{
    public void Configure(EntityTypeBuilder<ClinicDevice> builder)
    {
        builder.Property(device => device.Name).HasMaxLength(120);
        builder.HasIndex(device => device.Name).IsUnique();
    }
}
