namespace Clinic.Domain.Entities;

public sealed class ClinicBookingSettings
{
    private ClinicBookingSettings() { }

    public ClinicBookingSettings(int clinicId, ClinicBookingMode mode)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clinicId);
        if (mode is not (ClinicBookingMode.Queue or ClinicBookingMode.Timed))
            throw new ArgumentOutOfRangeException(nameof(mode));

        Id = clinicId;
        Mode = mode;
    }

    public int Id { get; private set; }
    public ClinicBookingMode Mode { get; private set; }
    public ClinicBookingMode? ScheduledMode { get; private set; }
    public DateOnly? ScheduledEffectiveDate { get; private set; }

    public ClinicBookingMode GetModeOn(DateOnly date) =>
        ScheduledEffectiveDate is { } effectiveDate && date >= effectiveDate && ScheduledMode is { } scheduledMode
            ? scheduledMode
            : Mode;

    public bool HasPendingChangeOn(DateOnly date) => ScheduledEffectiveDate is { } effectiveDate && effectiveDate > date;

    public void ScheduleChange(ClinicBookingMode targetMode, DateOnly effectiveDate, DateOnly today)
    {
        var currentMode = GetModeOn(today);
        if (effectiveDate <= today || HasPendingChangeOn(today) || targetMode == currentMode ||
            targetMode is not (ClinicBookingMode.Queue or ClinicBookingMode.Timed))
        {
            throw new InvalidOperationException("The clinic booking change cannot be scheduled.");
        }

        Mode = currentMode;
        ScheduledMode = targetMode;
        ScheduledEffectiveDate = effectiveDate;
    }
}
