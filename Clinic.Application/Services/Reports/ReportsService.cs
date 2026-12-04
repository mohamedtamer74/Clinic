
using Clinic.Application.ViewModels.Reports;
using Clinic.Domain.Entities;
using Clinic.Domain.Enums;
using Microsoft.EntityFrameworkCore;

using Clinic.Application.Extensions;

namespace Clinic.Application.Services.Reports;

public class ReportsService : IReportsService
{
    private readonly IUnitOfWork _unitOfWork;

    public ReportsService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public IQueryable<Appointment> GetAppointmentsReportQuery(DateTime? startDate = null, DateTime? endDate = null, int? doctorId = null)
    {
        var query = _unitOfWork.Repository<Appointment>().AsQueryable()
            .AsNoTracking()
            .TagWith("Reports.Appointments");

        if (startDate.HasValue)
        {
            var from = startDate.Value.Date;
            query = query.Where(a => a.AppointmentDate >= from);
        }
        if (endDate.HasValue && endDate.Value.Date < DateTime.MaxValue.Date)
        {
            var until = endDate.Value.Date.AddDays(1);
            query = query.Where(a => a.AppointmentDate < until);
        }
        if (doctorId.HasValue)
        {
            query = query.Where(a => a.DoctorId == doctorId.Value);
        }

        return query;
    }

    public IQueryable<Invoice> GetInvoicesReportQuery(DateTime? startDate = null, DateTime? endDate = null, int? doctorId = null)
    {
        var query = _unitOfWork.Repository<Invoice>().AsQueryable()
            .AsNoTracking()
            .TagWith("Reports.Invoices");

        if (startDate.HasValue)
        {
            var from = startDate.Value.Date;
            query = query.Where(i => i.CreateDate >= from);
        }
        if (endDate.HasValue && endDate.Value.Date < DateTime.MaxValue.Date)
        {
            var until = endDate.Value.Date.AddDays(1);
            query = query.Where(i => i.CreateDate < until);
        }
        if (doctorId.HasValue)
        {
            query = query.ForDoctor(doctorId.Value);
        }

        return query;
    }

    public async Task<DoctorShiftEarningsViewModel?> GetDoctorShiftEarningsAsync(int doctorId, DateTime? date = null, CancellationToken cancellationToken = default)
    {
        var reportDate = date ?? DateTime.UtcNow.Date;
        var doctor = await _unitOfWork.Repository<Doctor>().AsQueryable().AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Schedules)
            .FirstOrDefaultAsync(d => d.Id == doctorId, cancellationToken);

        if (doctor == null) return null;

        var todaySchedule = doctor.Schedules.FirstOrDefault(s => s.DayOfWeek == reportDate.DayOfWeek);
        TimeSpan? startTime = todaySchedule?.StartTime;
        TimeSpan? endTime = todaySchedule?.EndTime;

        var shiftInvoices = GetInvoicesReportQuery(doctorId: doctorId)
            .Where(i => (i.Appointment != null ? i.Appointment.AppointmentDate : i.DeviceBooking!.StartsAt).Date == reportDate.Date);
        var shiftAppointments = GetAppointmentsReportQuery(reportDate, reportDate, doctorId);
        var totalAppointments = await shiftAppointments.CountAsync(cancellationToken);
        var completedAppointments = await shiftAppointments.CountAsync(a => a.Status == AppointmentStatus.Completed, cancellationToken);
        var totalEarnings = await shiftInvoices.SumAsync(i => i.PaidAmount - i.RefundedAmount, cancellationToken);

        return new DoctorShiftEarningsViewModel
        {
            DoctorId = doctorId,
            DoctorName = doctor.User?.Name ?? string.Empty,
            ReportDate = reportDate,
            ShiftStartTime = startTime,
            ShiftEndTime = endTime,
            TotalAppointments = totalAppointments,
            CompletedAppointments = completedAppointments,
            TotalEarnings = totalEarnings
        };
    }

    public IQueryable<PatientVisitReportViewModel> GetPatientVisitReportQuery()
    {
        return _unitOfWork.Repository<Patient>().AsQueryable()
            .AsNoTracking()
            .Select(p => new PatientVisitReportViewModel
            {
                PatientId = p.Id,
                PatientName = p.Name,
                TotalVisits = p.Visits.Count,
                TotalSpent = p.Appointments.Where(a => a.Invoice != null)
                    .Sum(a => a.Invoice!.PaidAmount - a.Invoice.RefundedAmount),
                LastVisitDate = p.Visits.OrderByDescending(v => v.VisitDate).FirstOrDefault() != null 
                    ? p.Visits.OrderByDescending(v => v.VisitDate).First().VisitDate 
                    : (DateTime?)null
            });
    }
}
