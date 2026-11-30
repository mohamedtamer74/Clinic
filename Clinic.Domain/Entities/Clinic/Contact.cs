namespace Clinic.Domain.Entities;

public class Contact : EntityBase
{
    public string PhoneNumber { get; set; } = null!;

    public ICollection<Patient> Patients { get; set; } = new HashSet<Patient>();
}
