namespace Clinic.Application.ViewModels;

public class PatientDetailsViewModel : IEntityDto
{
    public int? Id { get; set; }
    public string Name { get; set; } = null!;
    public int Age { get; set; }
    public Gender Gender { get; set; }
    public string PhoneNumber { get; set; } = null!;
    public string? Notes { get; set; }
    public string LastAction { get; set; } = null!;
    public int ContactId { get; set; }
    public bool ShowClinicalHistory { get; set; }
    public DateTime CreateDate { get; set; }
    public IList<PatientSiblingViewModel> RelatedPatients { get; set; } = [];
    public IList<PatientAppointmentItemViewModel> Appointments { get; set; } = [];
    public IList<PatientVisitItemViewModel> Visits { get; set; } = [];
}

public class PatientSiblingViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public int Age { get; set; }
    public Gender Gender { get; set; }
    public bool IsCurrent { get; set; }
}

public class PatientAppointmentItemViewModel
{
    public int Id { get; set; }
    public DateTime AppointmentDate { get; set; }
    public ClinicBookingMode BookingMode { get; set; }
    public int QueueNumber { get; set; }
    public AppointmentStatus Status { get; set; }
    public AppointmentType Type { get; set; }
    public string DoctorName { get; set; } = null!;
    public bool HasVisit { get; set; }
}

public class PatientVisitItemViewModel
{
    public int Id { get; set; }
    public DateTime VisitDate { get; set; }
    public string DoctorName { get; set; } = null!;
    public string? Diagnosis { get; set; }
    public string? Notes { get; set; }
    public decimal? InvoiceAmount { get; set; }
    public int? FollowUpAllowedDays { get; set; }
    public IList<PatientPrescriptionItemViewModel> PrescriptionItems { get; set; } = [];
}

public class PatientPrescriptionItemViewModel
{
    public string MedicineName { get; set; } = null!;
    public string Dosage { get; set; } = null!;
    public string Duration { get; set; } = null!;
    public string? Notes { get; set; }
}
