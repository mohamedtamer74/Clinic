namespace Clinic.Domain.Entities;

public class DoctorLeave : EntityBase
{
    public DateOnly Date { get; set; }

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;
}
