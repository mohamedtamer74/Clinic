namespace Clinic.Application.ViewModels;

public class PatientByContactViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public int Age { get; set; }
    public Gender Gender { get; set; }
    public DateTime? LastAppointmentDate { get; set; }
}
