namespace Clinic.Application.ViewModels;

public class PatientSearchResultViewModel
{
    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.PhoneNumber)]
    [RegularExpression(RegexPatterns.MobileNumber, ErrorMessage = Errors.InvalidMobileNumber)]
    public string PhoneNumber { get; set; } = null!;
    public int? ContactId { get; set; }
    public List<PatientByContactViewModel> Patients { get; set; } = [];
}
