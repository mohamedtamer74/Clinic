namespace Clinic.Application.FormViewModels;

public sealed class BillableServiceFormViewModel : IEntityDto
{
    public int? Id { get; set; }
    public Guid Version { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [StringLength(120)]
    [Display(Name = DisplayNames.Name)]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = Errors.RequiredField)]
    [Range(typeof(decimal), "0", "99999999", ErrorMessage = Errors.InvalidPrice)]
    [Display(Name = "ServiceUnitPrice")]
    public decimal? UnitPrice { get; set; }
}
