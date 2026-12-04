using Clinic.Application.Records;
using Clinic.Application.ViewModels;
using Clinic.Application.ViewModels.Appointments;
using Clinic.Domain.Models;

namespace Clinic.Application.Services;

public interface IAppointmentService
{
    Task<PatientSearchResultViewModel> SearchByPhoneAsync(string phoneNumber, CancellationToken cancellationToken = default);
    Task<AppointmentFormViewModel?> GetCreateViewModelAsync(int patientId, int contactId, CancellationToken cancellationToken = default);
    Task<bool> CreateAppointmentAsync(AppointmentFormViewModel viewModel, int? currentUserId, ModelStateDictionary modelState);
    Task<List<SelectListItem>> GetDoctorsSelectListAsync(CancellationToken cancellationToken = default);
    Task<List<DoctorViewModel>> GetDoctorsListAsync(CancellationToken cancellationToken = default);
    Task PopulateFormSelectListsAsync(AppointmentFormViewModel viewModel, CancellationToken cancellationToken = default);
    Task<PagedListResult<AppointmentViewModel>> GetPagedAsync(GetFilteredDto filters, int? doctorId, bool? isTodayOnly, int? filterDoctorId, int? filterStatus, DateTime? fromDate, DateTime? toDate, bool affectedByDoctorLeave = false, CancellationToken cancellationToken = default);
    Task<List<AvailableDayDto>> GetAvailableDaysAsync(int doctorId, CancellationToken cancellationToken = default, int? excludeAppointmentId = null);
    Task<List<AvailableTimeDto>> GetAvailableTimesAsync(int doctorId, DateOnly date, int? excludeAppointmentId, CancellationToken cancellationToken);
    Task<Appointment?> GetNextAppointmentAsync(int doctorId, int excludeAppointmentId, CancellationToken cancellationToken = default);
    
    // Queue Management
    Task<Appointment?> CallNextPatientAsync(int doctorId, int? currentUserId);
    Task<bool> SkipPatientAsync(int appointmentId, int? currentUserId);
    Task<List<AppointmentViewModel>> GetQueueForDoctorAsync(int doctorId, CancellationToken cancellationToken = default);
    Task MarkNoShowsAsync(int? currentUserId);
    Task<AppointmentDetailsViewModel?> GetAppointmentDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<(bool success, string? errorMessage, int doctorId)> CancelAppointmentAsync(int id, int? currentUserId);
    Task<AppointmentFormViewModel?> GetRescheduleViewModelAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> RescheduleAppointmentAsync(AppointmentFormViewModel viewModel, int? userId, ModelStateDictionary modelState);
    Task<bool> ResumePatientAsync(int appointmentId, int doctorId, int? userId);
}
