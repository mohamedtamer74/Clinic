namespace Clinic.Application.Services;

public interface IPatientService
{
    Task<PagedListResult<PatientViewModel>> GetPagedAsync(GetFilteredDto filters, CancellationToken cancellationToken = default, bool includeSoftDeleted = false);
    Task<PatientDetailsViewModel?> GetPatientDetailsAsync(int id, CancellationToken cancellationToken = default, bool includeClinicalHistory = true);
}
