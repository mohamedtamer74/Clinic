namespace Clinic.Application.FormViewModels;

public class DoctorLeaveFormViewModel
{
    public int DoctorId { get; set; }

    [Required]
    public DateOnly? Date { get; set; }
}
