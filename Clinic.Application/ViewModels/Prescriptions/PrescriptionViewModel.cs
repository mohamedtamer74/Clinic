﻿namespace Clinic.Application.ViewModels;

public class PrescriptionViewModel : IEntityDto
{
    public int? Id { get; set; }
    public string LastAction { get; set; } = null!; 
    public string DoctorName { get; set; } = null!;
    public string PatientName { get; set; } = null!;
    public DateTime CreateDate { get; set; }
    public DateTime VisitDate { get; set; }
}
