namespace Clinic.Application.ViewModels;

public class DoctorViewModel : IEntityDto
{
    public int? Id { get; set; }
    public string Name { get; set; } = null!;
    public int UserId { get; set; }
    public decimal ExaminationPrice { get; set; }
    public decimal FollowUpPrice { get; set; }
    public string SpecialtyName { get; set; } = null!;
    public string LastAction { get; set; } = null!;
}
