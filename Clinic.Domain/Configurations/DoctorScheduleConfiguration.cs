using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public class DoctorScheduleConfiguration : IEntityTypeConfiguration<DoctorSchedule>
{
    public void Configure(EntityTypeBuilder<DoctorSchedule> builder)
    {
        // ãíäÝÚÔ íßæä Ýí ÌÏæá ÏßÊæÑ ÓßÌæá ÇßÊÑ ãä ÕÝ áäÝÓ ÇáÏßÊæÑ æäÝÓ Çáíæã
        builder.HasIndex(ds => new { ds.DoctorId, ds.DayOfWeek })
            .IsUnique();
    }
}
