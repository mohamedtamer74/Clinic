using System.ComponentModel.DataAnnotations;
using Clinic.Application.Services;

namespace Clinic.Web.Models;

public class ClinicRequestFormViewModel
{
    [Required(ErrorMessage = Errors.RequiredField), StringLength(200)]
    [Display(Name = "OnboardingClinicName")]
    public string ClinicName { get; set; } = string.Empty;

    [Required(ErrorMessage = Errors.RequiredField), StringLength(200)]
    [Display(Name = "OnboardingOwnerName")]
    public string OwnerName { get; set; } = string.Empty;

    [Required(ErrorMessage = Errors.RequiredField), EmailAddress, StringLength(254)]
    [Display(Name = "OnboardingOwnerEmail")]
    public string OwnerEmail { get; set; } = string.Empty;

    [Phone, StringLength(32)]
    [Display(Name = "OnboardingOwnerPhone")]
    public string? OwnerPhone { get; set; }

    public ClinicApplicant ToApplicant() => new(ClinicName, OwnerName, OwnerEmail, OwnerPhone);
}

public sealed class ClinicCreationFormViewModel : ClinicRequestFormViewModel
{
    public ClinicSubscriptionFormViewModel Subscription { get; set; } = new();
    [Required(ErrorMessage = Errors.RequiredField), RegularExpression(ClinicTenant.SlugPattern, ErrorMessage = "ClinicSlugInvalid")]
    [Display(Name = "ClinicSlug")]
    public string Slug { get; set; } = string.Empty;
}

public sealed class ClinicApprovalFormViewModel
{
    public ClinicSubscriptionFormViewModel Subscription { get; set; } = new();
    public int RequestId { get; set; }

    [Required(ErrorMessage = Errors.RequiredField), RegularExpression(ClinicTenant.SlugPattern, ErrorMessage = "ClinicSlugInvalid")]
    [Display(Name = "ClinicSlug")]
    public string Slug { get; set; } = string.Empty;

    public ClinicRequestItem? Request { get; set; }
}

public sealed class ClinicSubscriptionFormViewModel
{
    public int? RevisionId { get; set; }
    public DateOnly? StartsOn { get; set; } = ClinicBookingCalendar.Today;
    public IReadOnlyList<SelectListItem> Plans { get; set; } = [];

    public ClinicSubscriptionSelection ToSelection() => new(RevisionId, StartsOn);
}

public sealed class ClinicActivationFormViewModel
{
    [Required(ErrorMessage = "ClinicInvitationUnavailable"), StringLength(64, MinimumLength = 64, ErrorMessage = "ClinicInvitationUnavailable")]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = Errors.RequiredField), StringLength(128, MinimumLength = 12, ErrorMessage = "ClinicOwnerPasswordPolicy")]
    [DataType(DataType.Password)]
    [Display(Name = DisplayNames.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = Errors.RequiredField), Compare(nameof(Password), ErrorMessage = "ClinicOwnerPasswordMismatch")]
    [DataType(DataType.Password)]
    [Display(Name = "ClinicConfirmPassword")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed record ClinicInvitationViewModel(string ActivationUrl, string LoginUrl, DateTime ExpiresAtUtc);
