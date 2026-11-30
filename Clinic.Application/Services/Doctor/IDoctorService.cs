namespace Clinic.Application.Services;

public interface IDoctorService
{
    Task<List<SelectListItem>> GetSpecialtiesSelectListAsync();
    Task<bool> CreateDoctorAsync(DoctorFormViewModel viewModel, int? currentUserId, ModelStateDictionary modelState);
    Task<bool?> EditDoctorAsync(DoctorFormViewModel viewModel, int? currentUserId, ModelStateDictionary modelState);
    Task<SchedulesOffcanvasViewModel> GetSchedulesViewModelAsync(int id);
    Task<LeavesOffcanvasViewModel?> GetLeavesViewModelAsync(int id);
    Task<(bool Success, string Message)> AddScheduleAsync(AddScheduleRequest request, int? currentUserId);
    Task<(bool Success, string Message)> DeleteScheduleAsync(int id);
    Task<(bool Success, string Message)> AddLeaveAsync(DoctorLeaveFormViewModel viewModel, int? currentUserId);
    Task<(bool Success, string Message)> DeleteLeaveAsync(int id);
    Task<DoctorDetailsViewModel?> GetDoctorDetailsAsync(int id);
    Task<DoctorViewModel?> DeleteDoctorAsync(int id, int? currentUserId);
    Task<DoctorViewModel?> RestoreDoctorAsync(int id, int? currentUserId);
    Task <int?> GetDoctorIdByUserIdAsync(int userId);
    Task<List<SelectListItem>> GetDoctorsSelectListAsync();
}
