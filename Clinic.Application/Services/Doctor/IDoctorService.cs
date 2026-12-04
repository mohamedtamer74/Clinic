namespace Clinic.Application.Services;

public interface IDoctorService
{
    Task<List<SelectListItem>> GetSpecialtiesSelectListAsync(CancellationToken cancellationToken = default);
    Task<bool> CreateDoctorAsync(DoctorFormViewModel viewModel, int? currentUserId, ModelStateDictionary modelState);
    Task<bool?> EditDoctorAsync(DoctorFormViewModel viewModel, int? currentUserId, ModelStateDictionary modelState);
    Task<SchedulesOffcanvasViewModel> GetSchedulesViewModelAsync(int id, CancellationToken cancellationToken = default);
    Task<LeavesOffcanvasViewModel?> GetLeavesViewModelAsync(int id, CancellationToken cancellationToken = default);
    Task<DoctorCalendarViewModel?> GetCalendarAsync(int doctorId, DateOnly weekStart, CancellationToken cancellationToken);
    Task<(bool Success, string Message)> AddScheduleAsync(AddScheduleRequest request, int? currentUserId);
    Task<(bool Success, string Message)> DeleteScheduleAsync(int id);
    Task<(bool Success, string Message)> AddLeaveAsync(DoctorLeaveFormViewModel viewModel, int? currentUserId);
    Task<(bool Success, string Message)> DeleteLeaveAsync(int id);
    Task<DoctorDetailsViewModel?> GetDoctorDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<DoctorViewModel?> DeleteDoctorAsync(int id, int? currentUserId);
    Task<DoctorViewModel?> RestoreDoctorAsync(int id, int? currentUserId);
    Task <int?> GetDoctorIdByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<List<SelectListItem>> GetDoctorsSelectListAsync(CancellationToken cancellationToken = default);
}
