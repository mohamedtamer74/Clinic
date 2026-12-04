namespace Clinic.Application.FormViewModels;

public class UserFormEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.Name)]
    public string Name { get; set; }
    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.UserName)]
    public string UserName { get; set; }
    [Display(Name = DisplayNames.PhoneNumber)]
    public string? PhoneNumber { get; set; }
    public string? CurrentPassword { get; set; }
    [Display(Name = DisplayNames.Password)]
    public string? Password { get; set; }
}
