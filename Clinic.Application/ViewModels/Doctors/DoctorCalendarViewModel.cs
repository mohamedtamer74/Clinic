namespace Clinic.Application.ViewModels;

public record DoctorCalendarViewModel(int DoctorId, string DoctorName, DateOnly WeekStart, List<DoctorCalendarDay> Days);

public record DoctorCalendarDay(DateOnly Date, bool IsOnLeave, List<DoctorCalendarShift> Shifts);

public record DoctorCalendarShift(DayOfWeek DayOfWeek, TimeSpan Start, TimeSpan End, int Capacity);
