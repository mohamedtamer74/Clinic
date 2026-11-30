namespace Clinic.Domain.Entities;

public class Specialty : EntityBase
{
    public string Name { get; set; } = null!;

    // Navigation
    public ICollection<Doctor> Doctors { get; set; } = new HashSet<Doctor>();
}
