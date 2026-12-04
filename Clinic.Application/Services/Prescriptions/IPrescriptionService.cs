namespace Clinic.Application.Services;

public interface IPrescriptionService
{
    Task<PagedListResult<PrescriptionViewModel>> GetPagedAsync(GetFilteredDto filters, int? doctorId, int? filterDoctorId, DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default);
    Task<List<SelectListItem>> GetDoctorsSelectListAsync(CancellationToken cancellationToken = default);
    Task<PrescriptionFormViewModel?> GetPrescriptionFormViewModelAsync(int? visitId, CancellationToken cancellationToken = default);
    Task<PrescriptionPrintViewModel?> GetPrescriptionPrintViewModelAsync(int prescriptionId, int? doctorId = null, CancellationToken cancellationToken = default);
}
