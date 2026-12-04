namespace Clinic.Application.Services;

public interface IVisitService
{
    Task<PagedListResult<VisitViewModel>> GetPagedAsync(GetFilteredDto filters, int? doctorId, bool? isTodayOnly, int? filterDoctorId, DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default);
    Task<VisitDetailsViewModel?> GetVisitDetailsAsync(int id, CancellationToken cancellationToken = default);
}
