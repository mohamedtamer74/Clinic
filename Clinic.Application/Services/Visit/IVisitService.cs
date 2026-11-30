namespace Clinic.Application.Services;

public interface IVisitService
{
    Task<PagedListResult<VisitViewModel>> GetPagedAsync(GetFilteredDto filters, int? doctorId, bool? isTodayOnly, int? filterDoctorId, DateTime? fromDate, DateTime? toDate);
    Task<VisitDetailsViewModel?> GetVisitDetailsAsync(int id);
}
