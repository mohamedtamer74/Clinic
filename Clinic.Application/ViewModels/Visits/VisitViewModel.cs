namespace Clinic.Application.ViewModels;

public class VisitViewModel : IEntityDto
{
    public int? Id { get; set; }
    public DateTime VisitDate { get; set; }
    public string PatientName { get; set; } = null!;
    public string DoctorName { get; set; } = null!;
    public string? Diagnosis { get; set; }
}
