namespace Clinic.Application.ViewModels;

public class SpecialtyViewModel : IEntityDto
{
    public int? Id { get; set; }
    public string? Name { get; set; }
    public string? LastAction { get; set; }
}
