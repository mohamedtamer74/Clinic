namespace Clinic.Application.ViewModels;

public sealed record ClinicBookingChangePreview(
    DateOnly EffectiveDate,
    DateOnly? EarliestDateKeepingBookings,
    IReadOnlyList<ClinicBookingChangeRow> Rows,
    string Revision)
{
    public int CancellableCount => Rows.Count(row => row.CanCancel);
    public int WithoutRefundCount => Rows.Count(row => row.CanCancel && row.ExpectedRefund == 0m);
    public int RefundCount => Rows.Count(row => row.ExpectedRefund > 0m);
    public int ProtectedCount => Rows.Count - CancellableCount;
    public decimal ExpectedRefundTotal => Rows.Sum(row => row.ExpectedRefund);
}

public sealed record ClinicBookingChangeRow(
    int AppointmentId,
    DateTime AppointmentDate,
    string DoctorName,
    string PatientName,
    AppointmentStatus AppointmentStatus,
    InvoiceStatus? InvoiceStatus,
    bool CanCancel,
    decimal ExpectedRefund);
