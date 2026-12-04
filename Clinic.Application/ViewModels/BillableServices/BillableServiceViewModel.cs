namespace Clinic.Application.ViewModels;

public sealed class BillableServiceViewModel : IEntityDto
{
    public int? Id { get; set; }
    public string Name { get; set; } = null!;
    public decimal UnitPrice { get; set; }
    public string LastAction { get; set; } = null!;
}
