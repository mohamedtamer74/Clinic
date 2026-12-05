using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public sealed class ClinicCreationRequestConfiguration : IEntityTypeConfiguration<ClinicCreationRequest>
{
    public void Configure(EntityTypeBuilder<ClinicCreationRequest> builder)
    {
        builder.Property(request => request.ClinicName).HasMaxLength(200);
        builder.Property(request => request.OwnerName).HasMaxLength(200);
        builder.Property(request => request.OwnerEmail).HasMaxLength(254);
        builder.Property(request => request.OwnerPhone).HasMaxLength(32);
        builder.Property(request => request.Version).IsRowVersion();
        builder.HasIndex(request => new { request.ApprovedAtUtc, request.SubmittedAtUtc });
        builder.HasOne(request => request.RequestedPlanRevision).WithMany()
            .HasForeignKey(request => request.RequestedPlanRevisionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(request => request.ApprovedClinic).WithMany()
            .HasForeignKey(request => request.ApprovedClinicId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(request => request.ApprovedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
