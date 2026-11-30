namespace Clinic.Application.FormViewModels;

public class VisitFormViewModel : IEntityDto
{
    public int? Id { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name =DisplayNames.Diagnosis)]
    public string Diagnosis { get; set; } = null!;

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.Notes)]
    public string? Notes { get; set; }
    [Display(Name = DisplayNames.Discount)]
    [Range(0, double.MaxValue)]
    public decimal? Discount { get; set; } // Cash discount amount.
    [Display(Name = DisplayNames.AllowedDays)]
    [Range(0, int.MaxValue)]
    public int? AllowedDays { get; set; } // عدد الأيام المسموح بها للمتابعة

    [Display(Name = DisplayNames.Name)]
    public string PatientName { get; set; } = null!;
    [Display(Name = DisplayNames.Age)]
    public int Age { get; set; }
    [Display(Name = DisplayNames.Notes)]
    public string? PatientNotes { get; set; }
    public int? UserId { get; set; }

    public int DoctorId { get; set; }
    public int PatientId { get; set; }

    // pubclic int? PrescriptionId { get; set; } // دي هضيفها بعدين لما نعمل ال prescription form view model

}
