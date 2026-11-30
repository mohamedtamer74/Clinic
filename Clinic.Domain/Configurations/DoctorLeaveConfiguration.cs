using Clinic.Core.Consts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public class DoctorLeaveConfiguration : IEntityTypeConfiguration<DoctorLeave>
{
    public void Configure(EntityTypeBuilder<DoctorLeave> builder)
    {
        builder.HasIndex(leave => new { leave.DoctorId, leave.Date })
            .IsUnique()
            .HasFilter($"[LastAction] <> '{LastActionName.Delete}'");
    }
}
