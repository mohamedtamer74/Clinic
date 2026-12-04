using Clinic.Application.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Application.FormViewModels;

public class AppointmentFormViewModel : IEntityDto
{
    public int? Id { get; set; }
    public Guid Version { get; set; }

    public int PatientId { get; set; }
    public int ContactId { get; set; }

    [Display(Name = DisplayNames.Name)]
    public string PatientName { get; set; } = null!;

    [Display(Name = DisplayNames.PhoneNumber)]
    public string PhoneNumber { get; set; } = null!;

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.SelectDoctor)]
    public int DoctorId { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.AppointmentDate)]
    public DateTime AppointmentDate { get; set; }
    public TimeOnly? AppointmentTime { get; set; }

    public IEnumerable<SelectListItem>? Doctors { get; set; }
    public IEnumerable<SelectListItem>? AppointmentTypes { get; set; }
    public IEnumerable<DoctorViewModel>? DoctorsList { get; set; }
}
