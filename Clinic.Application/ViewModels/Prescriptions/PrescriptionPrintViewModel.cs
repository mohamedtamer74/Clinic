namespace Clinic.Application.ViewModels;

public class PrescriptionPrintViewModel
{
    // Doctor Info
    public string DoctorName { get; set; } = null!;
    public string SpecialtyName { get; set; } = null!;
    public string? DoctorPhone { get; set; }
    public string? DoctorEmail { get; set; }

    // Patient Info
    public string PatientName { get; set; } = null!;
    public int PatientAge { get; set; }
    public string PatientGender { get; set; } = null!;

    // Visit Info
    public DateTime VisitDate { get; set; }
    public string? Diagnosis { get; set; }

    // Prescription Items
    public IList<PrescriptionPrintItemViewModel> Items { get; set; } = [];
}

public class PrescriptionPrintItemViewModel
{
    public string MedicineName { get; set; } = null!;
    public string Dosage { get; set; } = null!;
    public string Duration { get; set; } = null!;
    public string? Notes { get; set; }
}
