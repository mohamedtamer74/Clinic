using System.ComponentModel.DataAnnotations;

namespace Clinic.Domain.Entities;

public sealed class ClinicDevice : EntityBase
{
    [ConcurrencyCheck]
    public Guid Version { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = null!;
    public bool IsActive { get; set; } = true;
}
