using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public sealed class ClinicSubscriptionPlanConfiguration : IEntityTypeConfiguration<ClinicSubscriptionPlan>
{
    public void Configure(EntityTypeBuilder<ClinicSubscriptionPlan> builder)
    {
        builder.Property(plan => plan.Version).IsRowVersion();
    }
}
