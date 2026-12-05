namespace Clinic.Domain.Entities;

public class Patient : EntityBase, Clinic.Domain.Interfaces.IClinicOwnedPatientData
{
    public int ClinicId { get; set; }

    public string Name { get; set; } = null!;

    public int Age { get; set; }

    public Gender Gender { get; set; }

    // Navigation
    public int ContactId { get; set; }
    public Contact Contact { get; set; } = null!;
    public ICollection<Appointment> Appointments { get; set; } = new HashSet<Appointment>();
    public ICollection<Visit> Visits { get; set; } = new HashSet<Visit>();
    public ICollection<Invoice> Invoices { get; set; } = new HashSet<Invoice>();
}
