using Clinic.Application.Records;
using Clinic.Application.ViewModels;
using Clinic.Application.ViewModels.Appointments;
using Clinic.Domain.Models;

namespace Clinic.Application.Services;

public interface IAppointmentService
{
    Task<PatientSearchResultViewModel> SearchByPhoneAsync(string phoneNumber);
    Task<AppointmentFormViewModel?> GetCreateViewModelAsync(int patientId, int contactId);
    Task<bool> CreateAppointmentAsync(AppointmentFormViewModel viewModel, int? currentUserId, ModelStateDictionary modelState);
    Task<List<SelectListItem>> GetDoctorsSelectListAsync();
    Task<List<DoctorViewModel>> GetDoctorsListAsync();
    Task PopulateFormSelectListsAsync(AppointmentFormViewModel viewModel);
    Task<PagedListResult<AppointmentViewModel>> GetPagedAsync(GetFilteredDto filters, int? doctorId, bool? isTodayOnly, int? filterDoctorId, int? filterStatus, DateTime? fromDate, DateTime? toDate, bool affectedByDoctorLeave = false);
    Task<List<AvailableDayDto>> GetAvailableDaysAsync(int doctorId);
    Task<Appointment?> GetNextAppointmentAsync(int doctorId, int excludeAppointmentId);
    
    // Queue Management
    Task<Appointment?> CallNextPatientAsync(int doctorId, int? currentUserId);
    Task<bool> SkipPatientAsync(int appointmentId, int? currentUserId);
    Task<List<AppointmentViewModel>> GetQueueForDoctorAsync(int doctorId);
    Task MarkNoShowsAsync(int? currentUserId);
    Task<AppointmentDetailsViewModel?> GetAppointmentDetailsAsync(int id);
    Task<(bool success, string? errorMessage, int doctorId)> CancelAppointmentAsync(int id, int? currentUserId);
    Task<AppointmentFormViewModel?> GetRescheduleViewModelAsync(int id);
    Task<bool> RescheduleAppointmentAsync(AppointmentFormViewModel viewModel, int? userId, ModelStateDictionary modelState);
    Task<bool> ResumePatientAsync(int appointmentId, int doctorId, int? userId);
}
