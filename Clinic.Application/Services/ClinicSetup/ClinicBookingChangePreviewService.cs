using System.Security.Cryptography;
using System.Text.Json;

namespace Clinic.Application.Services;

public sealed class ClinicBookingChangePreviewService(IUnitOfWork unitOfWork)
{
    public async Task<ClinicBookingChangePreview> PreviewAsync(DateOnly effectiveDate, CancellationToken cancellationToken)
    {
        var bookings = await ActiveBookingsFrom(effectiveDate).AsNoTracking()
            .Select(appointment => new
            {
                appointment.Id,
                appointment.AppointmentDate,
                DoctorName = appointment.Doctor.User.Name,
                PatientName = appointment.Patient.Name,
                appointment.Status,
                appointment.Version,
                HasVisit = appointment.VisitId.HasValue || appointment.Visit != null,
                InvoiceStatus = appointment.Invoice == null ? (InvoiceStatus?)null : appointment.Invoice.Status,
                InvoiceVersion = appointment.Invoice == null ? (Guid?)null : appointment.Invoice.Version,
                CashHeld = appointment.Invoice == null ? 0m : appointment.Invoice.PaidAmount - appointment.Invoice.RefundedAmount
            })
            .ToListAsync(cancellationToken);

        var rows = bookings.Select(booking =>
        {
            var canCancel = !booking.HasVisit && Appointment.IsChangeableBookingStatus(booking.Status);
            var refund = canCancel ? Math.Max(0m, booking.CashHeld) : 0m;
            return new ClinicBookingChangeRow(booking.Id, booking.AppointmentDate, booking.DoctorName, booking.PatientName,
                booking.Status, booking.InvoiceStatus, canCancel, refund);
        }).OrderBy(row => row.AppointmentDate.Date)
          .ThenBy(row => row.DoctorName)
          .ThenBy(row => row.AppointmentDate)
          .ThenBy(row => row.AppointmentId)
          .ToList();

        var lastBookingDate = rows.Count == 0 ? (DateOnly?)null : DateOnly.FromDateTime(rows[^1].AppointmentDate);
        DateOnly? earliestDate = lastBookingDate == DateOnly.MaxValue ? null : lastBookingDate?.AddDays(1) ?? effectiveDate;
        var revision = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(bookings.OrderBy(booking => booking.Id))));
        return new ClinicBookingChangePreview(effectiveDate, earliestDate, rows, revision);
    }

    public Task<bool> HasActiveBookingsAsync(DateOnly effectiveDate, CancellationToken cancellationToken) =>
        ActiveBookingsFrom(effectiveDate).AnyAsync(cancellationToken);

    public IQueryable<Appointment> ActiveBookingsFrom(DateOnly effectiveDate)
    {
        var cutoff = effectiveDate.ToDateTime(TimeOnly.MinValue);
        // Keep active bookings visible even if their patient or doctor record has been archived.
        return unitOfWork.Repository<Appointment>().AsQueryable(includeSoftDeleted: true)
            .Where(appointment => appointment.LastAction != LastActionName.Delete && appointment.AppointmentDate >= cutoff &&
                appointment.Status != AppointmentStatus.Cancelled && appointment.Status != AppointmentStatus.Completed &&
                appointment.Status != AppointmentStatus.NoShow);
    }
}
