namespace Clinic.Application.Services;

public sealed class DeviceBookingService(IUnitOfWork unitOfWork)
{
    public const int BookingWindowDays = 30;
    public const int SlotMinutes = 30;
    public const int MaxServiceLines = 50;

    public async Task<List<DeviceSlot>> GetAvailabilityAsync(int deviceId, DateOnly date, CancellationToken cancellationToken)
    {
        var now = ClinicBookingCalendar.Now;
        if (!IsInBookingWindow(date, now))
            return [];

        if (!await IsActiveDeviceAsync(deviceId, cancellationToken))
            return [];

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var occupied = await BookingsOnDay(deviceId, dayStart).AsNoTracking()
            .Select(booking => new { booking.StartsAt, booking.EndsAt }).ToListAsync(cancellationToken);

        var slots = new List<DeviceSlot>();
        for (var minute = 0; minute < 1440; minute += SlotMinutes)
        {
            var start = dayStart.AddMinutes(minute);
            var end = start.AddMinutes(SlotMinutes);
            if (start >= now && !occupied.Any(booking => start < booking.EndsAt && booking.StartsAt < end))
                slots.Add(new(minute, minute + SlotMinutes));
        }
        return slots;
    }

    public async Task<BookingResult> BookAsync(int deviceId, int? patientId, int? visitId, int? requestingDoctorUserId,
        DateOnly date, int startMinute, int endMinute, int? actorId, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync();
        var now = ClinicBookingCalendar.Now;
        if (!IsInBookingWindow(date, now))
            return new("DeviceBookingInvalidDate");
        if (startMinute < 0 || endMinute > 1440 || endMinute <= startMinute ||
            startMinute % SlotMinutes != 0 || endMinute % SlotMinutes != 0)
            return new("DeviceBookingInvalidRange");

        if (requestingDoctorUserId.HasValue && !visitId.HasValue)
            return new(Errors.NotAuthorize);

        if (visitId.HasValue)
        {
            var visit = await unitOfWork.Repository<Visit>().AsQueryable().AsNoTracking()
                .Where(visit => visit.Id == visitId && (!requestingDoctorUserId.HasValue || visit.Doctor.UserId == requestingDoctorUserId))
                .Select(visit => new { visit.PatientId }).FirstOrDefaultAsync(cancellationToken);
            if (visit is null || (patientId.HasValue && patientId != visit.PatientId))
                return new(Errors.NotFound);
            patientId = visit.PatientId;
        }

        if (!patientId.HasValue || !await unitOfWork.Repository<Patient>().AsQueryable().AsNoTracking()
            .AnyAsync(patient => patient.Id == patientId, cancellationToken))
            return new("DeviceBookingPatientRequired");

        if (!await IsActiveDeviceAsync(deviceId, cancellationToken))
            return new("DeviceBookingDeviceUnavailable");

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var startsAt = dayStart.AddMinutes(startMinute);
        var endsAt = dayStart.AddMinutes(endMinute);
        if (startsAt < now || await BookingsOnDay(deviceId, dayStart).AnyAsync(
            booking => startsAt < booking.EndsAt && booking.StartsAt < endsAt, cancellationToken))
            return new("DeviceBookingSlotUnavailable");

        var booking = new DeviceBooking
        {
            DeviceId = deviceId,
            PatientId = patientId.Value,
            VisitId = visitId,
            StartsAt = startsAt,
            EndsAt = endsAt
        };
        booking.SetCreatedOn(actorId);
        await unitOfWork.Repository<DeviceBooking>().AddAsync(booking);
        await unitOfWork.Complete();
        await transaction.CommitAsync(cancellationToken);
        return new(null, booking.Id);
    }

    public async Task<BookingResult> CompleteAsync(int id, Guid version, int? actualMinutes, IReadOnlyList<ServiceUse> requestedServices,
        int? requestingDoctorUserId, int? actorId, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync();
        var booking = await unitOfWork.Repository<DeviceBooking>().AsQueryable().Include(booking => booking.Invoice)
            .FirstOrDefaultAsync(booking => booking.Id == id && (!requestingDoctorUserId.HasValue ||
                booking.Visit != null && booking.Visit.Doctor.UserId == requestingDoctorUserId), cancellationToken);
        if (booking is null)
            return new(Errors.NotFound);
        if (booking.Version != version)
            return new("WorkflowChanged");
        if (booking.Status != DeviceBookingStatus.Confirmed || booking.StartsAt > ClinicBookingCalendar.Now)
            return new("DeviceBookingStatusUnavailable");
        if (actualMinutes is < 1 or > 1440)
            return new("DeviceBookingInvalidActualMinutes");

        if (booking.Invoice is null)
        {
            if (requestedServices.Count is < 1 or > MaxServiceLines ||
                requestedServices.Any(line => line.Quantity is < 1 or > 10000) ||
                requestedServices.Select(line => line.ServiceId).Distinct().Count() != requestedServices.Count)
                return new("DeviceBookingInvalidServices");

            var ids = requestedServices.Select(line => line.ServiceId).ToArray();
            var services = await unitOfWork.Repository<BillableService>().AsQueryable().AsNoTracking()
                .Where(service => ids.Contains(service.Id)).ToDictionaryAsync(service => service.Id, cancellationToken);
            if (services.Count != requestedServices.Count)
                return new("DeviceBookingInvalidServices");

            foreach (var line in requestedServices)
            {
                var service = services[line.ServiceId];
                booking.ServiceLines.Add(new DeviceSessionLine
                {
                    BillableServiceId = service.Id, ServiceName = service.Name,
                    UnitPrice = service.UnitPrice, Quantity = line.Quantity
                });
            }
            booking.Invoice = new Invoice
            {
                PatientId = booking.PatientId,
                TotalAmount = booking.ServiceLines.Sum(line => line.Quantity * line.UnitPrice)
            };
            booking.Invoice.SetCreatedOn(actorId);
            booking.Invoice.RecordIssue(actorId);
        }
        else if (requestedServices.Count > 0)
        {
            return new("DeviceBookingExistingInvoice");
        }

        booking.ActualMinutes = actualMinutes;
        booking.Status = DeviceBookingStatus.Completed;
        booking.SetLastUpdatedOn(actorId);
        await unitOfWork.Complete();
        await transaction.CommitAsync(cancellationToken);
        return new(null, booking.Id, booking.Invoice.Id);
    }

    public async Task<string?> ChangeStatusAsync(int id, Guid version, DeviceBookingStatus target, int? actorId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync();
        var booking = await unitOfWork.Repository<DeviceBooking>().AsQueryable().Include(booking => booking.Invoice)
            .FirstOrDefaultAsync(booking => booking.Id == id, cancellationToken);
        if (booking is null)
            return Errors.NotFound;
        if (booking.Version != version)
            return "WorkflowChanged";
        if (!CanChangeStatus(booking.Status, target, booking.EndsAt, ClinicBookingCalendar.Now))
            return "DeviceBookingStatusUnavailable";

        if (target == DeviceBookingStatus.Cancelled && booking.Invoice is not null)
            booking.Invoice.RequestCancellation(actorId);
        else
            booking.Status = target;

        booking.SetLastUpdatedOn(actorId);
        await unitOfWork.Complete();
        await transaction.CommitAsync(cancellationToken);
        return null;
    }

    public static bool CanChangeStatus(DeviceBookingStatus current, DeviceBookingStatus target,
        DateTime endsAt, DateTime now) => current == DeviceBookingStatus.Confirmed && target switch
    {
        DeviceBookingStatus.Cancelled => true,
        DeviceBookingStatus.NoShow => now >= endsAt,
        _ => false
    };

    private static bool IsInBookingWindow(DateOnly date, DateTime now)
    {
        var today = DateOnly.FromDateTime(now);
        return date >= today && date < today.AddDays(BookingWindowDays);
    }

    private Task<bool> IsActiveDeviceAsync(int deviceId, CancellationToken cancellationToken) =>
        unitOfWork.Repository<ClinicDevice>().AsQueryable().AsNoTracking()
            .AnyAsync(device => device.Id == deviceId && device.IsActive, cancellationToken);

    private IQueryable<DeviceBooking> BookingsOnDay(int deviceId, DateTime dayStart)
    {
        var nextDay = dayStart.AddDays(1);
        return unitOfWork.Repository<DeviceBooking>().AsQueryable()
            .Where(booking => booking.DeviceId == deviceId && booking.StartsAt >= dayStart &&
                booking.StartsAt < nextDay && booking.Status != DeviceBookingStatus.Cancelled);
    }

    public sealed record DeviceSlot(int Start, int End);
    public sealed record ServiceUse(int ServiceId, int Quantity);
    public sealed record BookingResult(string? Error, int? BookingId = null, int? InvoiceId = null);
}
