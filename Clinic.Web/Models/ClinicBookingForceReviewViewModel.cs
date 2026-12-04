namespace Clinic.Web.Models;

public sealed record ClinicBookingForceReviewViewModel(
    ClinicBookingChangePreview Preview, ClinicBookingMode TargetMode, string Proof);
