namespace Clinic.Application.Extensions;

public static class DateTimeExtensions
{
    public static string Format(this DateTime dateTime)
    {
        return dateTime.ToString(Shared.DateTimeFormat);
    }
}
