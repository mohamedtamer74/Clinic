namespace Clinic.Application.FormViewModels;

public class DoctorScheduleFormViewModel
{
    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.SelectDayOfWeek)]
    public int WeekDay { get; set; }
    public IEnumerable<SelectListItem>? DaysOfWeek { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.StartTime)]
    public TimeSpan StartTime { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.EndTime)]
    public TimeSpan EndTime { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.MaxPatientsPerDay)]
    public int MaxPatientsPerDay { get; set; }
}
