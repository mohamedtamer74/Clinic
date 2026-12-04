namespace Clinic.Application.FormViewModels;

public sealed class DeviceFormViewModel : IEntityDto
{
    public int? Id { get; set; }
    public Guid Version { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [StringLength(120)]
    [Display(Name = "DeviceName")]
    public string Name { get; set; } = null!;
}
