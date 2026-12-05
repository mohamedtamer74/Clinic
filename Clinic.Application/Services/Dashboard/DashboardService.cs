
using Clinic.Application.Extensions;

namespace Clinic.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClinicDataScope _clinicScope;

    public DashboardService(IUnitOfWork unitOfWork, IClinicDataScope clinicScope)
    {
        _unitOfWork = unitOfWork;
        _clinicScope = clinicScope;
    }

    public async Task<DashboardViewModel> GetDashboardDataAsync(int? doctorId = null, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default)
    {
        // ── Selected period (defaults to today) ──────────────────────────────
        var legacyClinic = _clinicScope.ClinicId == ClinicTenant.LegacyClinicId;
        var start = (startDate ?? (legacyClinic ? DateTime.UtcNow.Date : ClinicBookingCalendar.Now.Date)).Date;
        var end = (endDate ?? start).Date;
        if (end < start)
        {
            (start, end) = (end, start);
        }

        // ── Previous period of the same length (for comparison) ──────────────
        var periodDays = (end - start).Days + 1;
        var previousStart = start.AddDays(-Math.Min(periodDays, (start - DateTime.MinValue).Days));
        var periodEndExclusive = end == DateTime.MaxValue.Date ? DateTime.MaxValue : end.AddDays(1);


        var appointmentRepo = _unitOfWork.Repository<Appointment>();
        var invoiceRepo = _unitOfWork.Repository<Invoice>();

        // ═════════════════════════════════════════════════════════════════════
        // ── Base queries for the selected period and the previous one ────────
        // ═════════════════════════════════════════════════════════════════════
        var appointments = appointmentRepo.AsQueryable().AsNoTracking()
            .Where(a => a.AppointmentDate >= previousStart && a.AppointmentDate < periodEndExclusive);
        if (doctorId.HasValue)
            appointments = appointments.Where(a => a.DoctorId == doctorId.Value);

        var appointmentsQuery = appointments.Where(a => a.AppointmentDate >= start);
        var invoices = invoiceRepo.AsQueryable().AsNoTracking();
        if (doctorId.HasValue)
            invoices = invoices.ForDoctor(doctorId.Value);
        var datedInvoices = invoices.Select(invoice => new
        {
            Date = invoice.Appointment != null ? invoice.Appointment.AppointmentDate : invoice.DeviceBooking!.StartsAt,
            invoice.Status, invoice.PaidAmount, invoice.RefundedAmount
        }).Where(invoice => invoice.Date >= previousStart && invoice.Date < periodEndExclusive);

        var periods = await appointments
            .GroupBy(a => a.AppointmentDate >= start)
            .Select(g => new
            {
                Current = g.Key,
                Total = g.Count(),
                Completed = g.Count(a => a.Status == AppointmentStatus.Completed),
                Waiting = g.Count(a => a.Status == AppointmentStatus.Waiting),
                InProgress = g.Count(a => a.Status == AppointmentStatus.InProgress),
                NoShow = g.Count(a => a.Status == AppointmentStatus.NoShow),
                Cancelled = g.Count(a => a.Status == AppointmentStatus.Cancelled)
            })
            .ToDictionaryAsync(period => period.Current, cancellationToken);
        var current = periods.GetValueOrDefault(true);
        var previous = periods.GetValueOrDefault(false);
        var financialPeriods = legacyClinic ? await datedInvoices.GroupBy(i => i.Date >= start)
            .Select(group => new
            {
                Current = group.Key,
                Paid = group.Count(i => i.Status == InvoiceStatus.Paid || i.Status == InvoiceStatus.RefundPending),
                Unpaid = group.Count(i => i.Status == InvoiceStatus.Unpaid),
                Refunded = group.Count(i => i.Status == InvoiceStatus.Refunded),
                Revenue = group.Sum(i => i.PaidAmount),
                NetRevenue = group.Sum(i => i.PaidAmount - i.RefundedAmount)
            }).ToDictionaryAsync(period => period.Current, cancellationToken) : null;
        var currentMoney = financialPeriods?.GetValueOrDefault(true);
        var previousMoney = financialPeriods?.GetValueOrDefault(false);
        // ── Average Waiting Time (completed visits that checked in) ──────────
        var completedAppointments = legacyClinic ? await appointmentsQuery
            .Where(a => a.Status == AppointmentStatus.Completed && a.CheckInTime.HasValue && a.Visit != null)
            .Select(a => new { CheckIn = a.CheckInTime.Value, VisitStart = a.Visit.VisitDate })
            .ToListAsync(cancellationToken) : [];

        var averageWaitingTimeMinutes = completedAppointments.Count > 0
            ? completedAppointments.Average(a => (a.VisitStart - a.CheckIn).TotalMinutes)
            : 0.0;

        // ═════════════════════════════════════════════════════════════════════
        // ── 3. Charts Data ───────────────────────────────────────────────────
        // ═════════════════════════════════════════════════════════════════════
        var hourlyPatients = await appointmentsQuery
            .GroupBy(a => a.AppointmentDate.Hour)
            .Select(g => new HourlyDataViewModel { Hour = g.Key, Count = g.Count() })
            .OrderBy(h => h.Hour)
            .ToListAsync(cancellationToken);

        var hourlyRevenue = legacyClinic ? await datedInvoices.Where(invoice => invoice.Date >= start)
            .GroupBy(i => i.Date.Hour)
            .Select(g => new HourlyRevenueViewModel
            {
                Hour = g.Key,
                Revenue = g.Sum(i => i.PaidAmount - i.RefundedAmount)
            })
            .OrderBy(h => h.Hour)
            .ToListAsync(cancellationToken) : [];

        var statusDistribution = await appointmentsQuery
            .GroupBy(a => a.Status)
            .Select(g => new StatusDistributionViewModel
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        // ── Top 5 busiest hours ──────────────────────────────────────────────
        var topBusiestHours = hourlyPatients
            .OrderByDescending(h => h.Count)
            .Take(5)
            .ToList();

        // ── Top 5 doctors by number of bookings ──────────────────────────────
        var topDoctorStats = await appointmentsQuery
            .GroupBy(a => a.DoctorId)
            .Select(g => new { DoctorId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToListAsync(cancellationToken);

        var topDoctorIds = topDoctorStats.Select(s => s.DoctorId).ToList();
        var doctorNames = await _unitOfWork.Repository<Doctor>().AsQueryable().AsNoTracking()
            .Where(d => topDoctorIds.Contains(d.Id))
            .Select(d => new { d.Id, Name = d.User.Name })
            .ToListAsync(cancellationToken);

        var topDoctors = topDoctorStats
            .Select(s => new TopDoctorViewModel
            {
                DoctorId = s.DoctorId,
                DoctorName = doctorNames.FirstOrDefault(n => n.Id == s.DoctorId)?.Name ?? "—",
                AppointmentsCount = s.Count
            })
            .ToList();

        return new DashboardViewModel
        {
            TotalPatientsToday = current?.Total ?? 0,
            CompletedToday = current?.Completed ?? 0,
            WaitingToday = current?.Waiting ?? 0,
            InProgressToday = current?.InProgress ?? 0,
            NoShowToday = current?.NoShow ?? 0,
            CancellationCount = current?.Cancelled ?? 0,
            TotalRevenueToday = currentMoney?.Revenue ?? 0m,
            AverageWaitingTimeMinutes = (decimal)averageWaitingTimeMinutes,
            PaidInvoicesToday = currentMoney?.Paid ?? 0,
            UnpaidInvoicesToday = currentMoney?.Unpaid ?? 0,
            RefundedInvoicesToday = currentMoney?.Refunded ?? 0,
            NetRevenueToday = currentMoney?.NetRevenue ?? 0m,
            HourlyPatients = hourlyPatients,
            HourlyRevenue = hourlyRevenue,
            StatusDistribution = statusDistribution,
            TopBusiestHours = topBusiestHours,
            TopDoctors = topDoctors,
            Comparison = new ComparisonViewModel
            {
                TotalPatientsToday = current?.Total ?? 0,
                TotalPatientsYesterday = previous?.Total ?? 0,
                RevenueToday = currentMoney?.Revenue ?? 0m,
                RevenueYesterday = previousMoney?.Revenue ?? 0m,
                CompletedToday = current?.Completed ?? 0,
                CompletedYesterday = previous?.Completed ?? 0
            }
        };
    }
}
