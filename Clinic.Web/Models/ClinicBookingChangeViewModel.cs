namespace Clinic.Web.Models;

public sealed record ClinicBookingChangeViewModel(
    ClinicBookingMode CurrentMode,
    DateOnly MinimumDate,
    DateOnly EffectiveDate,
    ClinicBookingChangePreview? Preview,
    bool HasPendingChange = false)
{
    public ClinicBookingMode TargetMode => CurrentMode == ClinicBookingMode.Queue ? ClinicBookingMode.Timed : ClinicBookingMode.Queue;
    public const int VisibleRowLimit = 50;
}
