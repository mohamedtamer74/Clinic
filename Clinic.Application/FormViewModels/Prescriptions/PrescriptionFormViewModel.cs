namespace Clinic.Application.FormViewModels;

public class PrescriptionFormViewModel : IEntityDto
{
    public int? Id { get; set; }
    public int? VisitId { get; set; }
    public string PatientName { get; set; } = null!;
    public int? NextAppointmentId { get; set; }

    public List<PrescriptionItemFormViewModel> Items { get; set; } = [];
}

public class PrescriptionItemFormViewModel : IEntityDto
{
    public int? Id { get; set; }
    public int? PrescriptionId { get; set; }

    [Display(Name = DisplayNames.MedicineName)]
    public string MedicineName { get; set; } = null!;
    [Display(Name = DisplayNames.Dosage)]
    public string Dosage { get; set; } = null!;
    [Display(Name = DisplayNames.Duration)]
    public string Duration { get; set; } = null!;
}