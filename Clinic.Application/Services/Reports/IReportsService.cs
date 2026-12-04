
using Clinic.Application.ViewModels.Reports;

namespace Clinic.Application.Services.Reports;

public interface IReportsService
{
    IQueryable<Appointment> GetAppointmentsReportQuery(DateTime? startDate = null, DateTime? endDate = null, int? doctorId = null);
    IQueryable<Invoice> GetInvoicesReportQuery(DateTime? startDate = null, DateTime? endDate = null, int? doctorId = null);
    Task<DoctorShiftEarningsViewModel?> GetDoctorShiftEarningsAsync(int doctorId, DateTime? date = null, CancellationToken cancellationToken = default);
    IQueryable<PatientVisitReportViewModel> GetPatientVisitReportQuery();
}
