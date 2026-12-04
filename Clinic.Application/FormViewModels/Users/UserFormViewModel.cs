using Microsoft.AspNetCore.Mvc;

namespace Clinic.Application.FormViewModels
{
    public class UserFormViewModel
    {
        public int UserId { get; set; } = default;

        [Required(ErrorMessage = Errors.RequiredField)]
        [Display(Name = DisplayNames.Name)]
        public string Name { get; set; }
        [Display(Name = DisplayNames.Email)]
        public string? Email { get; set; }
        [Required(ErrorMessage = Errors.RequiredField)]
        [Display(Name = DisplayNames.UserName)]
        [Remote("AllowUserName", "Users", AdditionalFields = "UserId", ErrorMessage = Errors.Duplicated)]
        public string UserName { get; set; }
        [Display(Name = DisplayNames.PhoneNumber)]
        [Required(ErrorMessage = Errors.RequiredField)]
        [RegularExpression(RegexPatterns.MobileNumber, ErrorMessage = Errors.InvalidMobileNumber)]
        [Remote("AllowPhoneNumber", "Users", AdditionalFields = "UserId", ErrorMessage = Errors.Duplicated)]
        public string? PhoneNumber { get; set; }
        [Display(Name = DisplayNames.Password)]
        public string? Password { get; set; }
        public string? CurrentPassword { get; set; }

        [Required(ErrorMessage = Errors.RequiredField)]
        [Display(Name = DisplayNames.SelectRoles)]
        public int SelectedRole { get; set; }
        public IEnumerable<SelectListItem>? Roles { get; set; }
    }
}
