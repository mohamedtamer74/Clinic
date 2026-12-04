namespace Clinic.Application.Services;

public static class ClinicBookingCalendar
{
    private static readonly TimeZoneInfo ClinicTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");

    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ClinicTimeZone);
    public static DateOnly Today => DateOnly.FromDateTime(Now);
}
