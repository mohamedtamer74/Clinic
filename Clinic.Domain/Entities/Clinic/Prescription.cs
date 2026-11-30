namespace Clinic.Domain.Entities;

public class Prescription : EntityBase
{
    public int VisitId { get; set; }

    // Navigation
    public Visit Visit { get; set; } = null!;
    public ICollection<PrescriptionItem> Items { get; set; } = new HashSet<PrescriptionItem>();
}
