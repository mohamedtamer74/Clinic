namespace Clinic.Application.Services;

public interface IPatientService
{
    Task<PagedListResult<PatientViewModel>> GetPagedAsync(GetFilteredDto filters, CancellationToken cancellationToken = default);
    Task<PatientDetailsViewModel?> GetPatientDetailsAsync(int id, CancellationToken cancellationToken = default);
}
