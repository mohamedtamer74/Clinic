namespace Clinic.Application.Services;

public interface IPrescriptionService
{
    Task<PagedListResult<PrescriptionViewModel>> GetPagedAsync(GetFilteredDto filters, int? doctorId, int? filterDoctorId, DateTime? fromDate, DateTime? toDate);
    Task<List<SelectListItem>> GetDoctorsSelectListAsync();
    Task<PrescriptionFormViewModel?> GetPrescriptionFormViewModelAsync(int? visitId);
    Task<PrescriptionPrintViewModel?> GetPrescriptionPrintViewModelAsync(int prescriptionId);
}
