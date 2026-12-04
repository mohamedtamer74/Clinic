using Clinic.Domain.Entities;
using Clinic.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Application.Services.Jobs;

/// <summary>
/// Closes expired unserved bookings without changing financial records.
/// Recorded arrivals become AttendedNotSeen. Absent patients become NoShow unless the doctor is on leave.
/// </summary>
public class AppointmentJobService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBaseRepository<Appointment> _appointmentRepository;

    public AppointmentJobService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
        _appointmentRepository = _unitOfWork.Repository<Appointment>();
    }

    /// <summary>
    /// Ignores stale scheduled jobs if the doctor's session has been extended.
    /// </summary>
    public async Task MarkDoctorDayNoShowAsync(int doctorId, DateTime date)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var schedule = await _unitOfWork.Repository<DoctorSchedule>().AsQueryable()
            .FirstOrDefaultAsync(s => s.DoctorId == doctorId && s.DayOfWeek == date.DayOfWeek);
        var now = ClinicBookingCalendar.Now;
        if (date.Date > now.Date || (date.Date == now.Date &&
            (schedule == null || now.TimeOfDay < schedule.EndTime)))
            return;
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);

        var pendingAppointments = await GetPendingAppointments()
            .Include(a => a.Invoice)
            .Where(a =>
                a.DoctorId == doctorId &&
                a.AppointmentDate >= dayStart &&
                a.AppointmentDate < dayEnd)
            .ToListAsync();

        if (!pendingAppointments.Any())
            return;

        foreach (var appointment in pendingAppointments)
        {
            appointment.CloseUnserved();
            appointment.SetLastUpdatedOn(null);
        }

        await _unitOfWork.Complete();
        await transaction.CommitAsync();
    }

    /// <summary>
    /// Reconciles expired pending bookings. In-progress visits remain active.
    /// </summary>
    public async Task MarkExpiredAppointmentsNoShowAsync()
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var now = ClinicBookingCalendar.Now;
        var today = now.Date;

        // 1. الحجوزات المعلقة التي تاريخها قبل اليوم
        var pastAppointments = await GetPendingAppointments()
            .Include(a => a.Invoice)
            .Where(a => a.AppointmentDate < today)
            .ToListAsync();

        // 2. حجوزات اليوم المعلقة التي انتهت مواعيد جلسات أطبائها
        var todayAppointments = await GetPendingAppointments()
            .Include(a => a.Invoice)
            .Include(a => a.Doctor)
                .ThenInclude(d => d.Schedules)
            .Where(a => a.AppointmentDate >= today && a.AppointmentDate < today.AddDays(1))
            .ToListAsync();

        var expiredToday = todayAppointments.Where(a =>
        {
            var schedule = a.Doctor?.Schedules?.FirstOrDefault(s => s.DayOfWeek == a.AppointmentDate.DayOfWeek);
            return schedule != null && now.TimeOfDay >= schedule.EndTime;
        }).ToList();

        var allExpired = pastAppointments.Concat(expiredToday).DistinctBy(a => a.Id).ToList();

        if (!allExpired.Any())
            return;

        foreach (var appointment in allExpired)
        {
            appointment.CloseUnserved();
            appointment.SetLastUpdatedOn(null);
        }

        await _unitOfWork.Complete();
        await transaction.CommitAsync();
    }

    private IQueryable<Appointment> GetPendingAppointments()
    {
        var leaves = _unitOfWork.Repository<DoctorLeave>().AsQueryable();
        return _appointmentRepository.AsQueryable()
            .Where(a => a.Status == AppointmentStatus.Waiting || a.Status == AppointmentStatus.Skipped ||
                (a.Status == AppointmentStatus.Booked && (a.CheckInTime.HasValue ||
                    !leaves.Any(leave => leave.DoctorId == a.DoctorId &&
                        leave.Date == DateOnly.FromDateTime(a.AppointmentDate)))));
    }
}
