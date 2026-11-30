namespace Clinic.Application.ViewModels;

public class PatientViewModel : IEntityDto
{
    public int? Id { get; set; }
    public string Name { get; set; } = null!;
    public int Age { get; set; }
    public Gender Gender { get; set; }
    public string PhoneNumber { get; set; } = null!;
    public int ContactId { get; set; }
    public string LastAction { get; set; } = null!;
}
