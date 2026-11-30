namespace Clinic.Domain.Entities;

public class PrescriptionItem : EntityBase
{
    public string MedicineName { get; set; } = null!;

    public string Dosage { get; set; } = null!;

    public string Duration { get; set; } = null!;

    public string? Notes { get; set; }

    // Navigation
    public int PrescriptionId { get; set; }
    public Prescription Prescription { get; set; } = null!;
}
