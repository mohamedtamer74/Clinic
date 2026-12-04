namespace Clinic.Web.Models;

public sealed record ClinicSetupViewModel(
    ClinicBookingMode? Mode = null,
    bool IsConfigured = false,
    ClinicBookingMode? ScheduledMode = null,
    DateOnly? ScheduledEffectiveDate = null,
    ClinicBookingForceOperation? LatestForceOperation = null);
