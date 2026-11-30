namespace Clinic.Application.Services;

public interface IPatientService
{
    Task<PagedListResult<PatientViewModel>> GetPagedAsync(GetFilteredDto filters);
    Task<PatientDetailsViewModel?> GetPatientDetailsAsync(int id);
}
