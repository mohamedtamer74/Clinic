namespace Clinic.Application.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = Errors.RequiredField)]
        [Display(Name = DisplayNames.UserName)]
        public string Username { get; set; } = null!;


        [Required(ErrorMessage = Errors.RequiredField)]
        [DataType(DataType.Password)]
        [Display(Name = DisplayNames.Password)]
        public string Password { get; set; } = null!;

    }

}
