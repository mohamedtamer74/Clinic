using Microsoft.AspNetCore.Mvc;
namespace Clinic.Application.FormViewModels
{
    public class DoctorFormViewModel : IEntityDto
    {
        public int? Id { get; set; }
        public int UserId { get; set; }

        [Required(ErrorMessage = Errors.RequiredField)]
        [Display(Name = DisplayNames.Name)]
        public string Name { get; set; } = null!;

        [Required(ErrorMessage = Errors.RequiredField)]
        [Display(Name = DisplayNames.UserName)]
        [Remote("AllowUserName", "Users", AdditionalFields = "UserId", ErrorMessage = Errors.Duplicated)]
        public string UserName { get; set; } = null!;

        [Display(Name = DisplayNames.PhoneNumber)]
        [Required(ErrorMessage = Errors.RequiredField)]
        [RegularExpression(RegexPatterns.MobileNumber, ErrorMessage = Errors.InvalidMobileNumber)]
        [Remote("AllowPhoneNumber", "Users", AdditionalFields = "UserId", ErrorMessage = Errors.Duplicated)]
        public string? PhoneNumber { get; set; }

        [Display(Name = DisplayNames.Password)]
        public string? Password { get; set; }

        [Required(ErrorMessage = Errors.RequiredField)]
        [Display(Name = DisplayNames.ExaminationPrice)]
        [Range(1, double.MaxValue, ErrorMessage = Errors.InvalidPrice)]
        public int ExaminationPrice { get; set; }

        [Required(ErrorMessage = Errors.RequiredField)]
        [Display(Name = DisplayNames.FollowUpPrice)]
        public int FollowUpPrice { get; set; }

        [Required(ErrorMessage = Errors.RequiredField)]
        [Display(Name = DisplayNames.SelectSpecialty)]
        public int SelectSpecialty { get; set; }
        public IEnumerable<SelectListItem>? Specialties { get; set; }

        public IList<DoctorScheduleFormViewModel> DoctorSchedules { get; set; } = [];

    }
}
