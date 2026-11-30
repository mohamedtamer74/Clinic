namespace Clinic.Application.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = Errors.RequiredField)]
        [Display(Name = DisplayNames.UserName)]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = Errors.RequiredField)]
        [DataType(DataType.Password)]
        [Display(Name = DisplayNames.Password)]
        public string Password { get; set; } = string.Empty;

    }
}
