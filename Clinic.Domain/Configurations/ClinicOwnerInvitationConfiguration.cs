using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public sealed class ClinicOwnerInvitationConfiguration : IEntityTypeConfiguration<ClinicOwnerInvitation>
{
    public void Configure(EntityTypeBuilder<ClinicOwnerInvitation> builder)
    {
        builder.HasKey(invitation => invitation.ClinicId);
        builder.HasOne(invitation => invitation.Clinic).WithOne()
            .HasForeignKey<ClinicOwnerInvitation>(invitation => invitation.ClinicId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(invitation => invitation.IssuedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(invitation => invitation.OwnerName).HasMaxLength(200);
        builder.Property(invitation => invitation.OwnerEmail).HasMaxLength(254);
        builder.Property(invitation => invitation.OwnerPhone).HasMaxLength(32);
        builder.Property(invitation => invitation.TokenHash).HasMaxLength(64).IsUnicode(false).IsFixedLength();
        builder.Property(invitation => invitation.Version).IsRowVersion();
    }
}
