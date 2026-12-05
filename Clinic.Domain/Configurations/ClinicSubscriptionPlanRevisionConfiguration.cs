using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public sealed class ClinicSubscriptionPlanRevisionConfiguration : IEntityTypeConfiguration<ClinicSubscriptionPlanRevision>
{
    public void Configure(EntityTypeBuilder<ClinicSubscriptionPlanRevision> builder)
    {
        builder.HasOne(revision => revision.Plan).WithMany()
            .HasForeignKey(revision => revision.PlanId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(revision => new { revision.PlanId, revision.Revision }).IsUnique();
        builder.Property(revision => revision.Name).HasMaxLength(100);
        builder.Property(revision => revision.Description).HasMaxLength(300);
        builder.Property(revision => revision.EnglishName).HasMaxLength(100);
        builder.Property(revision => revision.EnglishDescription).HasMaxLength(300);
        builder.Property(revision => revision.Price).HasPrecision(18, 2);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_ClinicPlanRevision_Price", "[Price] >= 0");
            table.HasCheckConstraint("CK_ClinicPlanRevision_Period", "[Period] IN (1, 2)");
            table.HasCheckConstraint("CK_ClinicPlanRevision_Grace", "[GraceDays] BETWEEN 0 AND 365");
            table.HasCheckConstraint("CK_ClinicPlanRevision_Modules", "[Modules] BETWEEN 1 AND 31");
        });
    }
}
