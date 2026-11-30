namespace Clinic.Application.ViewModels;

public class DashboardViewModel
{
    // ── KPIs ─────────────────────────────────────────────
    public int? DoctorId { get; set; }
    public int TotalPatientsToday { get; set; }
    public int CompletedToday { get; set; }
    public int WaitingToday { get; set; }
    public int InProgressToday { get; set; }
    public int NoShowToday { get; set; }
    public int CancellationCount { get; set; }
    public decimal TotalRevenueToday { get; set; }
    public decimal AverageWaitingTimeMinutes { get; set; }

    // ── Financial Summary ────────────────────────────────
    public int PaidInvoicesToday { get; set; }
    public int UnpaidInvoicesToday { get; set; }
    public int RefundedInvoicesToday { get; set; }
    public decimal NetRevenueToday { get; set; }

    // ── Top Doctors (most booked) ────────────────────────
    public List<TopDoctorViewModel> TopDoctors { get; set; } = new();

    // ── Charts ───────────────────────────────────────────
    public List<HourlyDataViewModel> HourlyPatients { get; set; } = new();
    public List<HourlyRevenueViewModel> HourlyRevenue { get; set; } = new();
    public List<StatusDistributionViewModel> StatusDistribution { get; set; } = new();

    // ── Comparison (Today vs Yesterday) ──────────────────
    public ComparisonViewModel Comparison { get; set; } = new();

    // ── Top Busy Hours ───────────────────────────────────
    public List<HourlyDataViewModel> TopBusiestHours { get; set; } = new();
}

public class HourlyDataViewModel
{
    public int Hour { get; set; }
    public int Count { get; set; }
}

public class HourlyRevenueViewModel
{
    public int Hour { get; set; }
    public decimal Revenue { get; set; }
}

public class StatusDistributionViewModel
{
    public AppointmentStatus Status { get; set; }
    public int Count { get; set; }
}

public class ComparisonViewModel
{
    public int TotalPatientsToday { get; set; }
    public int TotalPatientsYesterday { get; set; }
    public decimal RevenueToday { get; set; }
    public decimal RevenueYesterday { get; set; }
    public int CompletedToday { get; set; }
    public int CompletedYesterday { get; set; }
}

public class TopDoctorViewModel
{
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public int AppointmentsCount { get; set; }
}

