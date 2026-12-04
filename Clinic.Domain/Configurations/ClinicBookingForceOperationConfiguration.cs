using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public sealed class ClinicBookingForceOperationConfiguration : IEntityTypeConfiguration<ClinicBookingForceOperation>
{
    public void Configure(EntityTypeBuilder<ClinicBookingForceOperation> builder)
    {
        builder.Property(operation => operation.Id).ValueGeneratedNever();
        builder.Property(operation => operation.Reason).HasMaxLength(500);
        builder.Property(operation => operation.PreviewRevision).HasMaxLength(64);
        builder.Property(operation => operation.RefundTotal).HasPrecision(18, 2);
        builder.HasIndex(operation => operation.Status).IsUnique().HasFilter("[Status] = 0");
    }
}
