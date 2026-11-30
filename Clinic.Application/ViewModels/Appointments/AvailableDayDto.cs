namespace Clinic.Application.ViewModels.Appointments;

public class AvailableDayDto
{
    public DateTime Date { get; set; }
    public string FormattedDate { get; set; } = string.Empty;
    public string DayName { get; set; } = string.Empty;
}