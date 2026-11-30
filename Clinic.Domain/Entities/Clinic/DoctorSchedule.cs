
namespace Clinic.Domain.Entities;

public class DoctorSchedule : EntityBase
{
    public DayOfWeek DayOfWeek { get; set; }

    public TimeSpan StartTime { get; set; }

    public TimeSpan EndTime { get; set; }

    public int MaxPatientsPerDay { get; set; } // ÇŞÕí ÚÏÏ ááãÑÖì İí Çáíæã

    // Navigation
    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;
}
