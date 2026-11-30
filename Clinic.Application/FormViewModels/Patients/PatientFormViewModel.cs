namespace Clinic.Application.FormViewModels;

public class PatientFormViewModel : IEntityDto
{
    public int? Id { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.Name)]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.Age)]
    [Range(1, 150, ErrorMessage = Errors.InvalidAge)]
    public int Age { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.PhoneNumber)]
    [RegularExpression(RegexPatterns.MobileNumber, ErrorMessage = Errors.InvalidMobileNumber)]
    public string PhoneNumber { get; set; } = null!;

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.Gender)]
    public Gender Gender { get; set; } = Gender.Male;
    public IEnumerable<SelectListItem>? Genders { get; set; }
}
