namespace Clinic.Domain.Entities;

public class Doctor : EntityBase, Clinic.Domain.Interfaces.IClinicOwnedData
{
    public int ClinicId { get; set; }

    public decimal ExaminationPrice { get; set; } // سعر الكشف العادي

    public decimal FollowUpPrice { get; set; }

    // Navigation
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int SpecialtyId { get; set; }
    public Specialty Specialty { get; set; } = null!;

    public ICollection<DoctorSchedule> Schedules { get; set; } = new HashSet<DoctorSchedule>();
    public ICollection<DoctorLeave> Leaves { get; set; } = new HashSet<DoctorLeave>();
    public ICollection<Appointment> Appointments { get; set; } = new HashSet<Appointment>();
    public ICollection<Visit> Visits { get; set; } = new HashSet<Visit>();
}

