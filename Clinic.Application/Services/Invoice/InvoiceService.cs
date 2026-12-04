namespace Clinic.Application.Services;

public class InvoiceService(IUnitOfWork unitOfWork, IClinicBookingForceOperations forceOperations) : IInvoiceService
{
    public async Task<InvoiceActionResult> PayAndCheckInAsync(int invoiceId, int? userId)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync();
        var pendingChange = await forceOperations.GetPendingAsync(CancellationToken.None);
        var invoice = await unitOfWork.Repository<Invoice>().AsQueryable()
            .Include(i => i.Appointment).ThenInclude(a => a.Doctor).ThenInclude(d => d.Schedules)
            .FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (invoice is null)
            return new(false, Errors.NotFound);

        var appointment = invoice.Appointment;
        if (pendingChange is not null && DateOnly.FromDateTime(appointment.AppointmentDate) >= pendingChange.EffectiveDate)
            return new(false, "ClinicBookingForceLocked");
        var now = ClinicBookingCalendar.Now;
        var schedule = appointment.Doctor.Schedules.FirstOrDefault(s => s.DayOfWeek == now.DayOfWeek);
        if (appointment.AppointmentDate.Date != now.Date || schedule == null ||
            now.TimeOfDay < schedule.StartTime || now.TimeOfDay >= schedule.EndTime ||
            appointment.Status != AppointmentStatus.Booked || appointment.CheckInTime.HasValue ||
            invoice.Status == InvoiceStatus.Refunded)
            return new(false, "CannotMarkAsPaid");

        var leaveDate = DateOnly.FromDateTime(now);
        if (await unitOfWork.Repository<DoctorLeave>().AsQueryable()
            .AnyAsync(leave => leave.DoctorId == appointment.DoctorId && leave.Date == leaveDate))
            return new(false, "DoctorOnLeave");

        if (invoice.Status == InvoiceStatus.Unpaid)
            invoice.RecordPayment(userId);

        if (appointment.BookingMode == ClinicBookingMode.Queue)
        {
            var date = appointment.AppointmentDate.Date;
            var maxQueue = await unitOfWork.Repository<Appointment>().AsQueryable(includeSoftDeleted: true)
                .Where(a => a.DoctorId == appointment.DoctorId && a.AppointmentDate >= date && a.AppointmentDate < date.AddDays(1))
                .Select(a => (int?)a.QueueNumber).MaxAsync();
            appointment.QueueNumber = (maxQueue ?? 0) + 1;
        }

        appointment.CheckInTime = DateTime.UtcNow;
        appointment.Status = AppointmentStatus.Waiting;
        appointment.SetLastUpdatedOn(userId);
        await unitOfWork.Complete();
        await transaction.CommitAsync();
        return new(true, DoctorId: appointment.DoctorId);
    }

    public async Task<InvoiceActionResult> ConfirmRefundAsync(int invoiceId, Guid version, int? userId)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync();
        var pendingChange = await forceOperations.GetPendingAsync(CancellationToken.None);
        var invoice = await unitOfWork.Repository<Invoice>().AsQueryable()
            .Include(i => i.Appointment).FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (invoice is null)
            return new(false, Errors.NotFound);
        if (pendingChange is not null && DateOnly.FromDateTime(invoice.Appointment.AppointmentDate) >= pendingChange.EffectiveDate)
            return new(false, "ClinicBookingForceLocked");
        if (invoice.Version != version)
            return new(false, "WorkflowChanged");
        if (invoice.Status != InvoiceStatus.RefundPending || invoice.RefundDue <= 0)
            return new(false, "CannotMarkAsRefunded");

        invoice.RecordRefund(userId);
        await unitOfWork.Complete();
        await transaction.CommitAsync();
        return new(true, DoctorId: invoice.Appointment.DoctorId);
    }
}
