using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public sealed class ClinicSubscriptionConfiguration : IEntityTypeConfiguration<ClinicSubscription>
{
    public void Configure(EntityTypeBuilder<ClinicSubscription> builder)
    {
        builder.HasKey(subscription => subscription.ClinicId);
        builder.HasOne(subscription => subscription.Clinic).WithOne()
            .HasForeignKey<ClinicSubscription>(subscription => subscription.ClinicId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(subscription => subscription.PlanRevision).WithMany()
            .HasForeignKey(subscription => subscription.PlanRevisionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(subscription => subscription.ApprovedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table => table.HasCheckConstraint("CK_ClinicSubscription_Dates", "[EndsOnExclusive] > [StartsOn]"));
    }
}
