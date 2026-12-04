using System.ComponentModel.DataAnnotations;

namespace Clinic.Domain.Entities;

public sealed class BillableService : EntityBase
{
    [ConcurrencyCheck]
    public Guid Version { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = null!;
    public decimal UnitPrice { get; set; }
}
