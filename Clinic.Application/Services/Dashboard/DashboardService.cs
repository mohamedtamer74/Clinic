
namespace Clinic.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _unitOfWork;

    public DashboardService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<DashboardViewModel> GetDashboardDataAsync(int? doctorId = null, DateTime? startDate = null, DateTime? endDate = null)
    {
        // ── Selected period (defaults to today) ──────────────────────────────
        var start = (startDate ?? DateTime.Today).Date;
        var end = (endDate ?? start).Date;
        if (end < start)
        {
            (start, end) = (end, start);
        }

        // ── Previous period of the same length (for comparison) ──────────────
        var periodDays = (end - start).Days + 1;
        var previousEnd = start.AddDays(-1);
        var previousStart = previousEnd.AddDays(-(periodDays - 1));

        var periodEndExclusive = end.AddDays(1);
        var previousEndExclusive = previousEnd.AddDays(1);

        var appointmentRepo = _unitOfWork.Repository<Appointment>();
        var invoiceRepo = _unitOfWork.Repository<Invoice>();

        // ═════════════════════════════════════════════════════════════════════
        // ── Base queries for the selected period and the previous one ────────
        // ═════════════════════════════════════════════════════════════════════
        var appointmentsQuery = appointmentRepo.AsQueryable()
            .Where(a => a.AppointmentDate >= start && a.AppointmentDate < periodEndExclusive);
        var previousAppointmentsQuery = appointmentRepo.AsQueryable()
            .Where(a => a.AppointmentDate >= previousStart && a.AppointmentDate < previousEndExclusive);
        var invoicesQuery = invoiceRepo.AsQueryable()
            .Where(i => i.Appointment.AppointmentDate >= start && i.Appointment.AppointmentDate < periodEndExclusive);
        var previousInvoicesQuery = invoiceRepo.AsQueryable()
            .Where(i => i.Appointment.AppointmentDate >= previousStart && i.Appointment.AppointmentDate < previousEndExclusive);

        if (doctorId.HasValue)
        {
            appointmentsQuery = appointmentsQuery.Where(a => a.DoctorId == doctorId.Value);
            previousAppointmentsQuery = previousAppointmentsQuery.Where(a => a.DoctorId == doctorId.Value);
            invoicesQuery = invoicesQuery.Where(i => i.Appointment.DoctorId == doctorId.Value);
            previousInvoicesQuery = previousInvoicesQuery.Where(i => i.Appointment.DoctorId == doctorId.Value);
        }

        // ═════════════════════════════════════════════════════════════════════
        // ── 1. KPIs ──────────────────────────────────────────────────────────
        // ═════════════════════════════════════════════════════════════════════
        var totalPatients = await appointmentsQuery.CountAsync();
        var completed = await appointmentsQuery.CountAsync(a => a.Status == AppointmentStatus.Completed);
        var waiting = await appointmentsQuery.CountAsync(a => a.Status == AppointmentStatus.Waiting);
        var inProgress = await appointmentsQuery.CountAsync(a => a.Status == AppointmentStatus.InProgress);
        var noShow = await appointmentsQuery.CountAsync(a => a.Status == AppointmentStatus.NoShow);
        var cancellationCount = await appointmentsQuery.CountAsync(a => a.Status == AppointmentStatus.Cancelled);

        // ── Average Waiting Time (completed visits that checked in) ──────────
        var completedAppointments = await appointmentsQuery
            .Where(a => a.Status == AppointmentStatus.Completed && a.CheckInTime.HasValue && a.Visit != null)
            .Select(a => new { CheckIn = a.CheckInTime.Value, VisitStart = a.Visit.VisitDate })
            .ToListAsync();

        var averageWaitingTimeMinutes = completedAppointments.Count > 0
            ? completedAppointments.Average(a => (a.VisitStart - a.CheckIn).TotalMinutes)
            : 0.0;

        // ═════════════════════════════════════════════════════════════════════
        // ── 2. Financial Summary ─────────────────────────────────────────────
        // ═════════════════════════════════════════════════════════════════════
        var paidInvoices = await invoicesQuery.CountAsync(i => i.Status == InvoiceStatus.Paid || i.Status == InvoiceStatus.RefundPending);
        var unpaidInvoices = await invoicesQuery.CountAsync(i => i.Status == InvoiceStatus.Unpaid);
        var refundedInvoices = await invoicesQuery.CountAsync(i => i.Status == InvoiceStatus.Refunded);

        var totalRevenue = await invoicesQuery.SumAsync(i => i.PaidAmount);

        var netRevenue = await invoicesQuery.SumAsync(i => i.PaidAmount - i.RefundedAmount);

        // ═════════════════════════════════════════════════════════════════════
        // ── 3. Charts Data ───────────────────────────────────────────────────
        // ═════════════════════════════════════════════════════════════════════
        var hourlyPatients = await appointmentsQuery
            .GroupBy(a => a.AppointmentDate.Hour)
            .Select(g => new HourlyDataViewModel { Hour = g.Key, Count = g.Count() })
            .OrderBy(h => h.Hour)
            .ToListAsync();

        var hourlyRevenue = await invoicesQuery
            .GroupBy(i => i.Appointment.AppointmentDate.Hour)
            .Select(g => new HourlyRevenueViewModel
            {
                Hour = g.Key,
                Revenue = g.Sum(i => i.PaidAmount - i.RefundedAmount)
            })
            .OrderBy(h => h.Hour)
            .ToListAsync();

        var statusDistribution = await appointmentsQuery
            .GroupBy(a => a.Status)
            .Select(g => new StatusDistributionViewModel
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToListAsync();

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
            .ToListAsync();

        var topDoctorIds = topDoctorStats.Select(s => s.DoctorId).ToList();
        var doctorNames = await _unitOfWork.Repository<Doctor>().AsQueryable()
            .Where(d => topDoctorIds.Contains(d.Id))
            .Select(d => new { d.Id, Name = d.User.Name })
            .ToListAsync();

        var topDoctors = topDoctorStats
            .Select(s => new TopDoctorViewModel
            {
                DoctorId = s.DoctorId,
                DoctorName = doctorNames.FirstOrDefault(n => n.Id == s.DoctorId)?.Name ?? "—",
                AppointmentsCount = s.Count
            })
            .ToList();

        // ═════════════════════════════════════════════════════════════════════
        // ── 4. Comparison (selected period vs previous period) ───────────────
        // ═════════════════════════════════════════════════════════════════════
        var totalPatientsPrevious = await previousAppointmentsQuery.CountAsync();
        var completedPrevious = await previousAppointmentsQuery.CountAsync(a => a.Status == AppointmentStatus.Completed);
        var revenuePrevious = await previousInvoicesQuery.SumAsync(i => i.PaidAmount);

        return new DashboardViewModel
        {
            TotalPatientsToday = totalPatients,
            CompletedToday = completed,
            WaitingToday = waiting,
            InProgressToday = inProgress,
            NoShowToday = noShow,
            CancellationCount = cancellationCount,
            TotalRevenueToday = totalRevenue,
            AverageWaitingTimeMinutes = (decimal)averageWaitingTimeMinutes,
            PaidInvoicesToday = paidInvoices,
            UnpaidInvoicesToday = unpaidInvoices,
            RefundedInvoicesToday = refundedInvoices,
            NetRevenueToday = netRevenue,
            HourlyPatients = hourlyPatients,
            HourlyRevenue = hourlyRevenue,
            StatusDistribution = statusDistribution,
            TopBusiestHours = topBusiestHours,
            TopDoctors = topDoctors,
            Comparison = new ComparisonViewModel
            {
                TotalPatientsToday = totalPatients,
                TotalPatientsYesterday = totalPatientsPrevious,
                RevenueToday = totalRevenue,
                RevenueYesterday = revenuePrevious,
                CompletedToday = completed,
                CompletedYesterday = completedPrevious
            }
        };
    }
}
