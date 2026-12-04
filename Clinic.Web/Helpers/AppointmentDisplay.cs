using System.Globalization;

namespace Clinic.Web.Helpers;

public static class AppointmentDisplay
{
    public static string BookingReference(ClinicBookingMode mode, DateTime date, int queueNumber, bool prefixQueueNumber = false)
    {
        if (mode == ClinicBookingMode.Timed)
            return date.ToString("h:mm tt", CultureInfo.CurrentUICulture);

        if (queueNumber == 0)
            return "–";

        return prefixQueueNumber ? $"#{queueNumber}" : queueNumber.ToString();
    }
}
