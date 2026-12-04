namespace Clinic.Domain.Entities;

public class Visit : EntityBase
{
    public DateTime VisitDate { get; set; } = DateTime.UtcNow; // بتشير إلى تاريخ الزيارة

    public string? Diagnosis { get; set; } // بتشير إلى تشخيص المريض خلال الزيارة

    public string? Notes { get; set; }

    // Navigation
    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int? PrescriptionId { get; set; }
    public Prescription? Prescription { get; set; }

    public FollowUp? FollowUp { get; set; }
}
