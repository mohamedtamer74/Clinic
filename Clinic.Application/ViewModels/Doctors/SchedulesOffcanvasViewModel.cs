namespace Clinic.Application.ViewModels;

public class SchedulesOffcanvasViewModel
{
    public int DoctorId { get; set; }
    public IList<ScheduleItemViewModel> Schedules { get; set; } = [];
}

public class ScheduleItemViewModel
{
    public int Id { get; set; }
    public int WeekDay { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int MaxPatientsPerDay { get; set; }
}

public class AddScheduleRequest
{
    public int DoctorId { get; set; }
    public int WeekDay { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int MaxPatientsPerDay { get; set; }
}
