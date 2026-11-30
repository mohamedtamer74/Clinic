namespace Clinic.Application.ViewModels;

public class DoctorDetailsViewModel : IEntityDto
{
    public int? Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = null!;
    public string UserName { get; set; } = null!;
    public string PhoneNumber { get; set; } = string.Empty;
    public string SpecialtyName { get; set; } = null!;
    public decimal ExaminationPrice { get; set; }
    public decimal FollowUpPrice { get; set; }
    public string LastAction { get; set; } = null!;
    public IList<DoctorScheduleFormViewModel> DoctorSchedules { get; set; } = [];
}
