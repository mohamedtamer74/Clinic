namespace Clinic.Domain.Entities;

public class Contact : EntityBase, Clinic.Domain.Interfaces.IClinicOwnedData
{
    public int ClinicId { get; set; }

    public string PhoneNumber { get; set; } = null!;

    public ICollection<Patient> Patients { get; set; } = new HashSet<Patient>();
}
