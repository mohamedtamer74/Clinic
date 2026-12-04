namespace Clinic.Application.Extensions;

public static class InvoiceQueryExtensions
{
    public static IQueryable<Invoice> ForDoctor(this IQueryable<Invoice> query, int doctorId) =>
        query.Where(invoice => invoice.Appointment != null && invoice.Appointment.DoctorId == doctorId ||
            invoice.DeviceBooking != null && invoice.DeviceBooking.Visit != null && invoice.DeviceBooking.Visit.DoctorId == doctorId);
}
