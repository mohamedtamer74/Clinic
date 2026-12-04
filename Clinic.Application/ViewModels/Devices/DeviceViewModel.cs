namespace Clinic.Application.ViewModels;

public sealed class DeviceViewModel : IEntityDto
{
    public int? Id { get; set; }
    public string Name { get; set; } = null!;
    public bool IsActive { get; set; }
}
