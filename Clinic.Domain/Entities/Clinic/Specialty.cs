namespace Clinic.Domain.Entities;

public class Specialty : EntityBase, Clinic.Domain.Interfaces.IClinicOwnedData
{
    public int ClinicId { get; set; }

    public string Name { get; set; } = null!;

    // Navigation
    public ICollection<Doctor> Doctors { get; set; } = new HashSet<Doctor>();
}
