using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Domain.Configurations;

public sealed class ClinicBookingSettingsConfiguration : IEntityTypeConfiguration<ClinicBookingSettings>
{
    public void Configure(EntityTypeBuilder<ClinicBookingSettings> builder)
    {
        builder.ToTable("ClinicBookingSettings", table =>
        {
            table.HasCheckConstraint("CK_ClinicBookingSettings_SingleClinic", $"[Id] = {ClinicBookingSettings.ClinicId}");
            table.HasCheckConstraint("CK_ClinicBookingSettings_Mode", $"[Mode] IN ({(int)ClinicBookingMode.Queue}, {(int)ClinicBookingMode.Timed})");
        });
        builder.Property(settings => settings.Id).ValueGeneratedNever();
    }
}
