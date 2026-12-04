using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public sealed class BillableServiceConfiguration : IEntityTypeConfiguration<BillableService>
{
    public void Configure(EntityTypeBuilder<BillableService> builder)
    {
        builder.Property(service => service.Name).HasMaxLength(120);
        builder.HasIndex(service => service.Name).IsUnique();
        builder.Property(service => service.UnitPrice).HasPrecision(18, 2);
        builder.ToTable(table => table.HasCheckConstraint("CK_BillableServices_UnitPrice", "[UnitPrice] >= 0"));
    }
}
