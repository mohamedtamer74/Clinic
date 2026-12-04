namespace Clinic.Domain.Entities;

public sealed class ClinicBookingSettings
{
    public const int ClinicId = 1;

    private ClinicBookingSettings() { }

    public ClinicBookingSettings(ClinicBookingMode mode)
    {
        if (mode is not (ClinicBookingMode.Queue or ClinicBookingMode.Timed))
            throw new ArgumentOutOfRangeException(nameof(mode));

        Id = ClinicId;
        Mode = mode;
    }

    public int Id { get; private set; }
    public ClinicBookingMode Mode { get; private set; }
}
