namespace Clinic.Application.FormViewModels;

public class SpecialtyFormViewModel : IEntityDto
{
    public int? Id { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.Name)]
    public string Name { get; set; } = null!;
}
