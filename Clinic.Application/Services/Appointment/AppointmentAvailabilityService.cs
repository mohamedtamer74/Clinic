using System.Globalization;
using Clinic.Application.ViewModels.Appointments;

namespace Clinic.Application.Services;

public sealed class AppointmentAvailabilityService(
    IUnitOfWork unitOfWork,
    IClinicBookingConfiguration bookingConfiguration,
    IClinicBookingForceOperations forceOperations,
    IStringLocalizer<Appointment> localization)
{
    public async Task<List<AvailableDayDto>> GetDaysAsync(int doctorId, int? excludeId, CancellationToken cancellationToken)
    {
        var now = ClinicBookingCalendar.Now;
        var doctor = await GetDoctorAsync(doctorId, cancellationToken);
        if (doctor is null)
            return [];

        var calendar = await LoadCalendarAsync(doctor.Id, now.Date, now.Date.AddDays(30), excludeId, cancellationToken);
        var days = new List<AvailableDayDto>();
        for (var offset = 0; offset < 30; offset++)
        {
            var date = now.Date.AddDays(offset);
            var day = EvaluateDay(doctor, date, now, calendar);
            if (day.Error is null && (day.Mode == ClinicBookingMode.Queue || day.Slots.Any()))
            {
                days.Add(new AvailableDayDto
                {
                    Date = date,
                    FormattedDate = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    DayName = localization[date.DayOfWeek.ToString()].Value,
                    RequiresTime = day.Mode == ClinicBookingMode.Timed
                });
            }
        }

        return days;
    }

    public async Task<List<AvailableTimeDto>> GetTimesAsync(int doctorId, DateOnly date, int? excludeId, CancellationToken cancellationToken)
    {
        if (date == DateOnly.MaxValue)
            return [];

        var doctor = await GetDoctorAsync(doctorId, cancellationToken);
        if (doctor is null)
            return [];

        var day = await GetDayAsync(doctor, date.ToDateTime(TimeOnly.MinValue), excludeId, cancellationToken);
        return day.Slots.Select(slot => new AvailableTimeDto(
            slot.StartsAt.ToString("HH:mm", CultureInfo.InvariantCulture),
            slot.EndsAt.ToString("HH:mm", CultureInfo.InvariantCulture))).ToList();
    }

    public async Task<BookingSelection> ResolveAsync(Doctor doctor, DateTime date, TimeOnly? time, int? excludeId, CancellationToken cancellationToken)
    {
        if (DateOnly.FromDateTime(date) == DateOnly.MaxValue)
            return new("InvalidAppointmentDate", ClinicBookingMode.Queue, date.Date, null);

        var day = await GetDayAsync(doctor, date.Date, excludeId, cancellationToken);
        if (day.Error is not null)
            return new(day.Error, day.Mode, date.Date, null);

        if (day.Mode == ClinicBookingMode.Queue)
            return time.HasValue ? new("BookingModeChanged", day.Mode, date.Date, null) : new(null, day.Mode, date.Date, null);

        if (time is null)
            return new("BookingTimeRequired", day.Mode, date.Date, null);

        var start = date.Date.Add(time.Value.ToTimeSpan());
        var slot = day.Slots.FirstOrDefault(candidate => candidate.StartsAt == start);
        return slot is null
            ? new("BookingTimeUnavailable", day.Mode, date.Date, null)
            : new(null, day.Mode, start, slot.DurationMinutes);
    }

    private Task<Doctor?> GetDoctorAsync(int doctorId, CancellationToken cancellationToken) =>
        unitOfWork.Repository<Doctor>().AsQueryable().AsNoTracking().Include(doctor => doctor.Schedules)
            .FirstOrDefaultAsync(doctor => doctor.Id == doctorId, cancellationToken);

    private async Task<BookingDay> GetDayAsync(Doctor doctor, DateTime date, int? excludeId, CancellationToken cancellationToken)
    {
        var calendar = await LoadCalendarAsync(doctor.Id, date, date.AddDays(1), excludeId, cancellationToken);
        return EvaluateDay(doctor, date, ClinicBookingCalendar.Now, calendar);
    }

    private async Task<BookingCalendar> LoadCalendarAsync(int doctorId, DateTime start, DateTime end, int? excludeId, CancellationToken cancellationToken)
    {
        var settings = await bookingConfiguration.GetSettingsAsync(cancellationToken);
        var pending = await forceOperations.GetPendingAsync(cancellationToken);
        var fromDate = DateOnly.FromDateTime(start);
        var toDate = DateOnly.FromDateTime(end);
        var leaves = await unitOfWork.Repository<DoctorLeave>().AsQueryable().AsNoTracking()
            .Where(leave => leave.DoctorId == doctorId && leave.Date >= fromDate && leave.Date < toDate)
            .Select(leave => leave.Date).ToListAsync(cancellationToken);
        var bookings = await unitOfWork.Repository<Appointment>().AsQueryable().AsNoTracking()
            .Where(appointment => appointment.DoctorId == doctorId && appointment.Id != excludeId &&
                appointment.AppointmentDate >= start && appointment.AppointmentDate < end && appointment.Status != AppointmentStatus.Cancelled)
            .Select(appointment => new Reservation(appointment.AppointmentDate, appointment.BookingMode,
                appointment.SlotDurationMinutes, appointment.Status)).ToListAsync(cancellationToken);
        return new BookingCalendar(settings, pending?.EffectiveDate, leaves.ToHashSet(), bookings.ToLookup(booking => booking.Start.Date));
    }

    private static BookingDay EvaluateDay(Doctor doctor, DateTime date, DateTime now, BookingCalendar calendar)
    {
        var day = DateOnly.FromDateTime(date);
        var mode = calendar.Settings?.GetModeOn(day) ?? ClinicBookingMode.Queue;
        if (calendar.LockedFrom is { } lockedFrom && day >= lockedFrom)
            return new(mode, "ClinicBookingForceLocked", []);
        if (date < now.Date)
            return new(mode, "InvalidAppointmentDate", []);
        if (calendar.Leaves.Contains(day))
            return new(mode, "DoctorOnLeave", []);

        var schedule = doctor.Schedules.SingleOrDefault(candidate => candidate.DayOfWeek == date.DayOfWeek);
        if (schedule is null || schedule.StartTime >= schedule.EndTime || schedule.MaxPatientsPerDay <= 0)
            return new(mode, DisplayNames.DoctorNotAvailable, []);
        if (date == now.Date && now.TimeOfDay >= schedule.EndTime)
            return new(mode, DisplayNames.InvalidAppointmentTime, []);

        var reservations = calendar.Reservations[date].ToList();
        if (reservations.Count >= schedule.MaxPatientsPerDay)
            return new(mode, DisplayNames.ReachedMaximumLimit, []);
        if (reservations.Any(booking => booking.Mode != mode && (Appointment.IsChangeableBookingStatus(booking.Status) || booking.Status == AppointmentStatus.InProgress)))
            return new(mode, "BookingDayHasOtherMode", []);

        return new(mode, null, mode == ClinicBookingMode.Timed ? FindSlots(date, now, schedule, reservations) : []);
    }

    private static IEnumerable<Slot> FindSlots(DateTime date, DateTime now, DoctorSchedule schedule, List<Reservation> reservations)
    {
        var minutes = Math.Max(1, (int)((schedule.EndTime - schedule.StartTime).TotalMinutes / schedule.MaxPatientsPerDay));
        var start = date.Add(schedule.StartTime);
        var end = date.Add(schedule.EndTime);
        // The booking form sends minute-resolution times. Round an older shift with seconds up to a whole minute.
        var remainder = start.Ticks % TimeSpan.TicksPerMinute;
        if (remainder > 0)
            start = start.AddTicks(TimeSpan.TicksPerMinute - remainder);

        for (var index = 0; index < schedule.MaxPatientsPerDay; index++, start = start.AddMinutes(minutes))
        {
            var slotEnd = start.AddMinutes(minutes);
            if (slotEnd > end)
                yield break;
            if (start >= now && !reservations.Any(booking => booking.Duration is { } duration &&
                start < booking.Start.AddMinutes(duration) && booking.Start < slotEnd))
                yield return new Slot(start, slotEnd, minutes);
        }
    }

    public sealed record BookingSelection(string? Error, ClinicBookingMode Mode, DateTime StartsAt, int? Duration);
    private sealed record BookingDay(ClinicBookingMode Mode, string? Error, IEnumerable<Slot> Slots);
    private sealed record Slot(DateTime StartsAt, DateTime EndsAt, int DurationMinutes);
    private sealed record Reservation(DateTime Start, ClinicBookingMode Mode, int? Duration, AppointmentStatus Status);
    private sealed record BookingCalendar(ClinicBookingSettings? Settings, DateOnly? LockedFrom, HashSet<DateOnly> Leaves,
        ILookup<DateTime, Reservation> Reservations);
}
