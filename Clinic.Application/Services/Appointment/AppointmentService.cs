using Clinic.Application.Records;
using Clinic.Application.Extensions;
using Clinic.Application.ViewModels.Appointments;

namespace Clinic.Application.Services;

public class AppointmentService : IAppointmentService
{
    private static readonly Dictionary<string, string> SortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        [nameof(AppointmentViewModel.PatientName)] = "Patient.Name",
        [nameof(AppointmentViewModel.PhoneNumber)] = "Contact.PhoneNumber",
        [nameof(AppointmentViewModel.DoctorName)] = "Doctor.User.Name",
        [nameof(AppointmentViewModel.AppointmentDate)] = nameof(Appointment.AppointmentDate),
        [nameof(AppointmentViewModel.QueueNumber)] = nameof(Appointment.QueueNumber),
        [nameof(AppointmentViewModel.CheckInTime)] = nameof(Appointment.CheckInTime),
        [nameof(AppointmentViewModel.Status)] = nameof(Appointment.Status),
        [nameof(AppointmentViewModel.Type)] = nameof(Appointment.Type),
        [nameof(AppointmentViewModel.LastAction)] = nameof(Appointment.LastAction)
    };

    private readonly IUnitOfWork _unitOfWork;
    private readonly IBaseRepository<Contact> _contactRepository;
    private readonly IBaseRepository<Patient> _patientRepository;
    private readonly IBaseRepository<Appointment> _appointmentRepository;
    private readonly IBaseRepository<Doctor> _doctorRepository;
    private readonly IBaseRepository<Visit> _visitRepository;
    private readonly IStringLocalizer<Appointment> _localization;
    private readonly IBaseRepository<FollowUp> _followUpRepository;
    private readonly IBaseRepository<DoctorSchedule> _scheduleRepository;
    private readonly AppointmentAvailabilityService _availability;
    private readonly IClinicBookingForceOperations _forceOperations;
    private readonly IClinicDataScope _clinicScope;
    private readonly IClinicSubscriptionAccess _subscription;

    public AppointmentService(
        IUnitOfWork unitOfWork,
        IStringLocalizer<Appointment> localization,
        IBaseRepository<Visit> visitRepository,
        IBaseRepository<FollowUp> followUpRepository,
        IBaseRepository<DoctorSchedule> scheduleRepository,
        AppointmentAvailabilityService availability,
        IClinicBookingForceOperations forceOperations,
        IClinicDataScope clinicScope, IClinicSubscriptionAccess subscription)
    {
        _unitOfWork = unitOfWork;
        _contactRepository = _unitOfWork.Repository<Contact>();
        _patientRepository = _unitOfWork.Repository<Patient>();
        _appointmentRepository = _unitOfWork.Repository<Appointment>();
        _doctorRepository = _unitOfWork.Repository<Doctor>();
        _localization = localization;
        _visitRepository = visitRepository;
        _followUpRepository = followUpRepository;
        _scheduleRepository = scheduleRepository;
        _availability = availability;
        _forceOperations = forceOperations;
        _clinicScope = clinicScope;
        _subscription = subscription;
    }

    public Task<List<AvailableDayDto>> GetAvailableDaysAsync(int doctorId, CancellationToken cancellationToken = default, int? excludeAppointmentId = null) =>
        _availability.GetDaysAsync(doctorId, excludeAppointmentId, cancellationToken);

    public Task<List<AvailableTimeDto>> GetAvailableTimesAsync(int doctorId, DateOnly date, int? excludeAppointmentId, CancellationToken cancellationToken) =>
        _availability.GetTimesAsync(doctorId, date, excludeAppointmentId, cancellationToken);

    public async Task<PatientSearchResultViewModel> SearchByPhoneAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        var result = new PatientSearchResultViewModel
        {
            PhoneNumber = phoneNumber?.Trim() ?? string.Empty
        };

        // هاتلي الكونتاكت اللي عنده نفس رقم التليفون
        var contact = await _contactRepository.AsQueryable().AsNoTracking()
            .FirstOrDefaultAsync(c => c.PhoneNumber == result.PhoneNumber, cancellationToken);

        // لو مفيش كونتاكت، رجع النتيجة زي ما هي
        if (contact is null)
            return result;

        // لو فيه كونتاكت، حط الـ ContactId في النتيجة
        result.ContactId = contact.Id;

        // كل المرضي
        var patients = await _patientRepository.AsQueryable().AsNoTracking()
            .Where(p => p.ContactId == contact.Id)
            .ToListAsync(cancellationToken);

        if (!patients.Any())
            return result;

        // هاتلي كل الـ Patients اللي عندهم الـ PatientIds دول
        result.Patients = await _patientRepository.AsQueryable().AsNoTracking()
            .Where(p => patients.Select(pa => pa.Id).Contains(p.Id))
            .Select(p => new PatientByContactViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Age = p.Age,
                Gender = p.Gender,
                LastAppointmentDate = p.Appointments
                    .Where(a => a.ContactId == contact.Id)
                    .Max(a => (DateTime?)a.AppointmentDate)
            })
            .OrderByDescending(p => p.LastAppointmentDate)
            .ToListAsync(cancellationToken);

        return result;
    }

    public async Task<AppointmentFormViewModel?> GetCreateViewModelAsync(int patientId, int contactId, CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.AsQueryable().AsNoTracking()
            .Include(p => p.Contact)
            .FirstOrDefaultAsync(p => p.Id == patientId && p.ContactId == contactId, cancellationToken);

        if (patient is null)
            return null;

        return new AppointmentFormViewModel
        {
            PatientId = patient.Id,
            ContactId = patient.ContactId,
            PatientName = patient.Name,
            PhoneNumber = patient.Contact.PhoneNumber,
            AppointmentDate = ClinicBookingCalendar.Now.Date,
            Doctors = await GetDoctorsSelectListAsync(cancellationToken),
            DoctorsList = await GetDoctorsListAsync(cancellationToken),
            AppointmentTypes = GetAppointmentTypesSelectList()
        };
    }

    public async Task<bool> CreateAppointmentAsync(
        AppointmentFormViewModel viewModel,
        int? currentUserId,
        ModelStateDictionary modelState)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var totalAmount = 0m;
        var patient = await _patientRepository.AsQueryable()
            .FirstOrDefaultAsync(p => p.Id == viewModel.PatientId && p.ContactId == viewModel.ContactId);

        if (patient is null)
        {
            modelState.AddModelError(string.Empty, _localization[Errors.NotFound].Value);
            await PopulateSelectListsAsync(viewModel);
            return false;
        }

        var doctor = await _doctorRepository.AsQueryable()
            .Include(d => d.Schedules)
            .FirstOrDefaultAsync(d => d.Id == viewModel.DoctorId);

        if (doctor is null)
        {
            modelState.AddModelError(nameof(viewModel.DoctorId), _localization[Errors.NotFound].Value);
            await PopulateSelectListsAsync(viewModel);
            return false;
        }

        var selection = await _availability.ResolveAsync(doctor, viewModel.AppointmentDate, viewModel.AppointmentTime, null, CancellationToken.None);
        if (selection.Error is { } bookingError)
        {
            modelState.AddModelError(nameof(viewModel.AppointmentDate), _localization[bookingError]);
            await PopulateSelectListsAsync(viewModel);
            return false;
        }

        // لو كل حاجة تمام، نحدد نوع الموعد (جديد أو متابعة)
        var type = await GetAppointmentTypeAsync(
            viewModel.PatientId,
            viewModel.DoctorId,
            selection.StartsAt);

        if (type == AppointmentType.New)
            totalAmount += doctor.ExaminationPrice;
        else if (type == AppointmentType.FollowUp)
            totalAmount += doctor.FollowUpPrice;

        var appointment = new Appointment
        {
            ClinicId = patient.ClinicId,
            PatientId = viewModel.PatientId,
            ContactId = viewModel.ContactId,
            DoctorId = viewModel.DoctorId,
            AppointmentDate = selection.StartsAt,
            BookingMode = selection.Mode,
            SlotDurationMinutes = selection.Duration,
            Type = type,
            Status = AppointmentStatus.Booked,
            QueueNumber = 0 // Queue number assigned only at check-in
        };

        appointment.SetCreatedOn(currentUserId);
        if (await _subscription.GetAsync(ClinicPlanModule.Billing) == ClinicModuleAccess.Full)
        {
            appointment.Invoice = new Invoice { TotalAmount = totalAmount, PatientId = patient.Id };
            appointment.Invoice.RecordIssue(currentUserId);
        }

        await _appointmentRepository.AddAsync(appointment);
        await _unitOfWork.Complete();
        await transaction.CommitAsync();

        return true;
    }

    public async Task<AppointmentFormViewModel?> GetRescheduleViewModelAsync(int id, CancellationToken cancellationToken = default)
    {
        var appointment = await _appointmentRepository.AsQueryable().AsNoTracking()
            .Include(a => a.Patient).Include(a => a.Contact).Include(a => a.Invoice)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (appointment == null || !appointment.CanChangeBooking || appointment.Invoice?.Status == InvoiceStatus.RefundPending)
            return null;
        var model = new AppointmentFormViewModel
        {
            Id = id, Version = appointment.Version, PatientId = appointment.PatientId,
            ContactId = appointment.ContactId, DoctorId = appointment.DoctorId,
            AppointmentDate = appointment.AppointmentDate.Date,
            AppointmentTime = appointment.BookingMode == ClinicBookingMode.Timed ? TimeOnly.FromDateTime(appointment.AppointmentDate) : null
        };
        await PopulateSelectListsAsync(model, cancellationToken);
        return model;
    }

    public async Task<bool> RescheduleAppointmentAsync(AppointmentFormViewModel model, int? userId, ModelStateDictionary modelState)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var pendingChange = await _forceOperations.GetPendingAsync(CancellationToken.None);
        var appointment = await _appointmentRepository.AsQueryable().Include(a => a.Invoice)
            .FirstOrDefaultAsync(a => a.Id == model.Id);
        var doctor = await _doctorRepository.AsQueryable().Include(d => d.Schedules)
            .FirstOrDefaultAsync(d => d.Id == model.DoctorId);
        var date = model.AppointmentDate.Date;
        string? error = null;
        AppointmentAvailabilityService.BookingSelection? selection = null;
        if (appointment == null || !appointment.CanChangeBooking ||
            (appointment.Invoice == null && _clinicScope.ClinicId == ClinicTenant.LegacyClinicId) ||
            appointment.Invoice?.Status == InvoiceStatus.RefundPending)
            error = "CannotReschedule";
        else if (appointment.Version != model.Version)
            error = "WorkflowChanged";
        else if (pendingChange is not null && DateOnly.FromDateTime(appointment.AppointmentDate) >= pendingChange.EffectiveDate)
            error = "ClinicBookingForceLocked";
        else if (doctor is null)
            error = DisplayNames.DoctorNotAvailable;
        else
        {
            selection = await _availability.ResolveAsync(doctor, date, model.AppointmentTime, appointment.Id, CancellationToken.None);
            error = selection.Error;
            if (error is null && appointment.DoctorId == model.DoctorId && appointment.AppointmentDate == selection.StartsAt)
                error = "ChooseDifferentAppointment";
        }

        if (error != null)
        {
            modelState.AddModelError(string.Empty, _localization[error]);
            if (appointment != null)
            {
                model.PatientId = appointment.PatientId;
                model.ContactId = appointment.ContactId;
            }
            await PopulateSelectListsAsync(model);
            return false;
        }

        var type = await GetAppointmentTypeAsync(appointment!.PatientId, model.DoctorId, selection!.StartsAt);
        var amount = type == AppointmentType.New ? doctor!.ExaminationPrice : doctor!.FollowUpPrice;
        if ((appointment.Invoice?.Discount ?? 0m) > amount)
        {
            modelState.AddModelError(string.Empty, _localization["DiscountExceedsNewPrice"]);
            model.PatientId = appointment.PatientId;
            model.ContactId = appointment.ContactId;
            await PopulateSelectListsAsync(model);
            return false;
        }
        appointment.DoctorId = model.DoctorId;
        appointment.AppointmentDate = selection.StartsAt;
        appointment.BookingMode = selection.Mode;
        appointment.SlotDurationMinutes = selection.Duration;
        appointment.Type = type;
        appointment.Status = AppointmentStatus.Booked;
        appointment.QueueNumber = 0;
        appointment.CheckInTime = null;
        appointment.Invoice?.Reprice(amount, userId);
        appointment.SetLastUpdatedOn(userId);
        await _unitOfWork.Complete();
        await transaction.CommitAsync();
        return true;
    }

    public async Task<List<SelectListItem>> GetDoctorsSelectListAsync(CancellationToken cancellationToken = default)
    {
        return await _doctorRepository.AsQueryable().AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .OrderBy(d => d.User.Name)
            .Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = d.User.Name + " - " + d.Specialty.Name
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<List<DoctorViewModel>> GetDoctorsListAsync(CancellationToken cancellationToken = default)
    {
        return await _doctorRepository.AsQueryable().AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .OrderBy(d => d.User.Name)
            .Select(d => new DoctorViewModel
            {
                Id = d.Id,
                Name = d.User.Name,
                SpecialtyName = d.Specialty.Name,
                ExaminationPrice = d.ExaminationPrice,
                FollowUpPrice = d.FollowUpPrice
            })
            .ToListAsync(cancellationToken);
    }

    public async Task PopulateFormSelectListsAsync(AppointmentFormViewModel viewModel, CancellationToken cancellationToken = default)
    {
        await PopulateSelectListsAsync(viewModel, cancellationToken);
    }

    public async Task<PagedListResult<AppointmentViewModel>> GetPagedAsync(GetFilteredDto filters, int? doctorId, bool? isTodayOnly, int? filterDoctorId, int? filterStatus, DateTime? fromDate, DateTime? toDate, bool affectedByDoctorLeave = false, CancellationToken cancellationToken = default)
    {
        IQueryable<Appointment> query = _appointmentRepository.AsQueryable().AsNoTracking();
        query = query.Include(a => a.Invoice);

        if (doctorId.HasValue)
            query = query.Where(a => a.DoctorId == doctorId.Value);

        // Filter by today only
        if (isTodayOnly == true)
        {
            var today = ClinicBookingCalendar.Now.Date;
            var tomorrow = today.AddDays(1);
            query = query.Where(a => a.AppointmentDate >= today && a.AppointmentDate < tomorrow);
        }
        else
        {
            // Filter by date range
            if (fromDate.HasValue)
            {
                var fromDateOnly = fromDate.Value.Date;
                query = query.Where(a => a.AppointmentDate >= fromDateOnly);
            }
            if (toDate.HasValue)
            {
                var toDateOnly = toDate.Value.Date.AddDays(1);
                query = query.Where(a => a.AppointmentDate < toDateOnly);
            }
        }

        // Filter by doctor
        if (filterDoctorId.HasValue && filterDoctorId.Value > 0)
            query = query.Where(a => a.DoctorId == filterDoctorId.Value);

        // Filter by status
        if (filterStatus.HasValue && filterStatus.Value > 0)
            query = query.Where(a => (int)a.Status == filterStatus.Value);

        if (affectedByDoctorLeave)
            query = query.Where(a => a.VisitId == null &&
                (a.Status == AppointmentStatus.Booked || a.Status == AppointmentStatus.Waiting ||
                 a.Status == AppointmentStatus.Skipped || a.Status == AppointmentStatus.AttendedNotSeen) &&
                a.Doctor.Leaves.Any(leave => leave.Date == DateOnly.FromDateTime(a.AppointmentDate)));

        var totalCount = await query.CountAsync(cancellationToken);
        query = query.ApplySearchWithInt(
            filters.SearchValue,
            a => a.QueueNumber,
            a => a.Patient.Name,
            a => a.Contact.PhoneNumber,
            a => a.Doctor.User.Name);

        var filteredCount = await query.CountAsync(cancellationToken);
        
        query = query.ApplySort(filters.SortColumn, filters.SortColumnDirection, SortColumns);

        var items = await query
            .Skip(filters.Skip)
            .Take(filters.PageSize)
            .ProjectToType<AppointmentViewModel>()
            .ToListAsync(cancellationToken);

        var now = ClinicBookingCalendar.Now;
        var todayDate = DateOnly.FromDateTime(now);
        var doctorIds = items.Select(a => a.DoctorId).Distinct().ToArray();
        var doctorLeaves = _unitOfWork.Repository<DoctorLeave>().AsQueryable().AsNoTracking();
        var todaySchedules = await _scheduleRepository.AsQueryable().AsNoTracking()
            .Where(s => doctorIds.Contains(s.DoctorId) && s.DayOfWeek == now.DayOfWeek &&
                !doctorLeaves.Any(leave => leave.DoctorId == s.DoctorId && leave.Date == todayDate))
            .Select(s => new { s.DoctorId, s.StartTime, s.EndTime })
            .ToListAsync(cancellationToken);
        var activeDoctorIds = todaySchedules
            .Where(s => s.StartTime <= now.TimeOfDay && now.TimeOfDay < s.EndTime)
            .Select(s => s.DoctorId).ToHashSet();
        foreach (var item in items)
            item.CanCheckIn = item.AppointmentDate.Date == now.Date && item.Status == AppointmentStatus.Booked &&
                !item.CheckInTime.HasValue && item.InvoiceId.HasValue && item.InvoiceStatus != InvoiceStatus.Refunded &&
                activeDoctorIds.Contains(item.DoctorId);

        return new PagedListResult<AppointmentViewModel>
        {
            Items = items,
            FilteredCount = filteredCount,
            TotalCount = totalCount
        };
    }

    
    private async Task PopulateSelectListsAsync(AppointmentFormViewModel viewModel, CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.AsQueryable().AsNoTracking()
            .Include(p => p.Contact)
            .FirstOrDefaultAsync(p => p.Id == viewModel.PatientId && p.ContactId == viewModel.ContactId, cancellationToken);

        if (patient is not null)
        {
            viewModel.PatientName = patient.Name;
            viewModel.PhoneNumber = patient.Contact.PhoneNumber;
        }

        viewModel.Doctors = await GetDoctorsSelectListAsync(cancellationToken);
        viewModel.DoctorsList = await GetDoctorsListAsync(cancellationToken);
        viewModel.AppointmentTypes = GetAppointmentTypesSelectList();
    }

    private List<SelectListItem> GetAppointmentTypesSelectList()
    {
        return Enum.GetValues<AppointmentType>()
            .Select(t => new SelectListItem
            {
                Value = ((int)t).ToString(),
                Text = _localization[t.ToString()].Value
            })
            .ToList();
    }

    private async Task<AppointmentType> GetAppointmentTypeAsync(
        int patientId,
        int doctorId,
        DateTime newDate)
    {
        var lastVisit = await _visitRepository.AsQueryable()
            .Where(v => v.PatientId == patientId && v.DoctorId == doctorId)
            .OrderByDescending(v => v.VisitDate)
            .FirstOrDefaultAsync();

        if (lastVisit is null)
            return AppointmentType.New;

        var followUp = await _followUpRepository.AsQueryable()
            .FirstOrDefaultAsync(f => f.VisitId == lastVisit.Id);

        if (followUp is null || followUp.AllowedDays <= 0 || newDate.Date < lastVisit.VisitDate.Date)
            return AppointmentType.New;

        var elapsedDays = (newDate.Date - lastVisit.VisitDate.Date).TotalDays;
        return elapsedDays <= followUp.AllowedDays
            ? AppointmentType.FollowUp
            : AppointmentType.New;
    }

    public async Task<Appointment?> GetNextAppointmentAsync(int doctorId, int excludeAppointmentId, CancellationToken cancellationToken = default)
    {
        var today = ClinicBookingCalendar.Now.Date;
        var tomorrow = today.AddDays(1);

        var nextAppointment = await _appointmentRepository.AsQueryable().AsNoTracking()
            .Where(a =>
                a.DoctorId == doctorId &&
                a.Id != excludeAppointmentId &&
                a.AppointmentDate >= today &&
                a.AppointmentDate < tomorrow &&
                a.Status == AppointmentStatus.Waiting)
            .OrderBy(a => a.BookingMode == ClinicBookingMode.Timed ? a.AppointmentDate : a.AppointmentDate.Date)
            .ThenBy(a => a.QueueNumber).ThenBy(a => a.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return nextAppointment;
    }

    public async Task<Appointment?> CallNextPatientAsync(int doctorId, int? currentUserId)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var today = ClinicBookingCalendar.Now.Date;
        var tomorrow = today.AddDays(1);

        var current = await _appointmentRepository.AsQueryable().FirstOrDefaultAsync(a =>
            a.DoctorId == doctorId && a.AppointmentDate.Date == today && a.Status == AppointmentStatus.InProgress);
        if (current != null)
            return current;

        // Get the next Waiting patient only (no skipped patients)
        var nextAppointment = await _appointmentRepository.AsQueryable()
            .Where(a =>
                a.DoctorId == doctorId &&
                a.AppointmentDate >= today &&
                a.AppointmentDate < tomorrow &&
                a.Status == AppointmentStatus.Waiting)
            .OrderBy(a => a.BookingMode == ClinicBookingMode.Timed ? a.AppointmentDate : a.AppointmentDate.Date)
            .ThenBy(a => a.QueueNumber).ThenBy(a => a.Id)
            .FirstOrDefaultAsync();

        if (nextAppointment != null)
        {
            nextAppointment.Status = AppointmentStatus.InProgress;
            nextAppointment.SetLastUpdatedOn(currentUserId);
            await _unitOfWork.Complete();
        }

        await transaction.CommitAsync();

        return nextAppointment;
    }

    public async Task<bool> ResumePatientAsync(int appointmentId, int doctorId, int? userId)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var appointment = await _appointmentRepository.AsQueryable().FirstOrDefaultAsync(a =>
            a.Id == appointmentId && a.DoctorId == doctorId && a.AppointmentDate.Date == ClinicBookingCalendar.Now.Date);
        if (appointment == null || appointment.Status != AppointmentStatus.Skipped ||
            await _appointmentRepository.AsQueryable().AnyAsync(a => a.DoctorId == doctorId && a.AppointmentDate.Date == ClinicBookingCalendar.Now.Date && a.Status == AppointmentStatus.InProgress))
            return false;
        appointment.Status = AppointmentStatus.InProgress;
        appointment.SetLastUpdatedOn(userId);
        await _unitOfWork.Complete();
        await transaction.CommitAsync();
        return true;
    }

    public async Task<bool> SkipPatientAsync(int appointmentId, int? currentUserId)
    {
        var appointment = await _appointmentRepository.AsQueryable()
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null || appointment.Status != AppointmentStatus.InProgress)
            return false;

        appointment.Status = AppointmentStatus.Skipped;
        appointment.SetLastUpdatedOn(currentUserId);

        await _unitOfWork.Complete();
        return true;
    }

    public async Task<List<AppointmentViewModel>> GetQueueForDoctorAsync(int doctorId, CancellationToken cancellationToken = default)
    {
        var today = ClinicBookingCalendar.Now.Date;
        var tomorrow = today.AddDays(1);

        var queue = await _appointmentRepository.AsQueryable().AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Contact)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Invoice)
            .Where(a =>
                a.DoctorId == doctorId &&
                a.AppointmentDate >= today &&
                a.AppointmentDate < tomorrow &&
                (a.Status == AppointmentStatus.Waiting || a.Status == AppointmentStatus.InProgress || a.Status == AppointmentStatus.Skipped))
            .OrderBy(a => a.Status == AppointmentStatus.InProgress ? 0 : a.Status == AppointmentStatus.Waiting ? 1 : 2)
            .ThenBy(a => a.BookingMode == ClinicBookingMode.Timed ? a.AppointmentDate : a.AppointmentDate.Date)
            .ThenBy(a => a.QueueNumber).ThenBy(a => a.Id)
            .ProjectToType<AppointmentViewModel>()
            .ToListAsync(cancellationToken);

        return queue;
    }

    public async Task<AppointmentDetailsViewModel?> GetAppointmentDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _appointmentRepository.AsQueryable().AsNoTracking()
            .Include(a => a.Patient).ThenInclude(p => p.Contact)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Specialty)
            .Include(a => a.Invoice)
            .Where(a => a.Id == id)
            .Select(a => new AppointmentDetailsViewModel
            {
                Id                  = a.Id,
                AppointmentDate     = a.AppointmentDate,
                BookingMode         = a.BookingMode,
                QueueNumber         = a.QueueNumber,
                CheckInTime         = a.CheckInTime,
                Status              = a.Status,
                Type                = a.Type,

                PatientId           = a.PatientId,
                PatientName         = a.Patient.Name,
                PatientAge          = a.Patient.Age,
                PatientGender       = a.Patient.Gender,
                PatientPhoneNumber  = a.Patient.Contact.PhoneNumber,

                DoctorId            = a.DoctorId,
                DoctorName          = a.Doctor.User.Name,
                DoctorSpecialty     = a.Doctor.Specialty.Name,

                InvoiceId           = a.Invoice != null ? a.Invoice.Id : (int?)null,
                TotalAmount         = a.Invoice != null ? a.Invoice.TotalAmount : 0m,
                Discount            = a.Invoice != null ? a.Invoice.Discount : null,
                PaidAmount          = a.Invoice != null ? a.Invoice.PaidAmount : 0m,
                RefundedAmount      = a.Invoice != null ? a.Invoice.RefundedAmount : 0m,
                InvoiceStatus       = a.Invoice != null ? a.Invoice.Status : (InvoiceStatus?)null,
                HasFinancialActivity = a.Invoice != null &&
                    (a.Invoice.PaidAmount > 0 || a.Invoice.RefundedAmount > 0 || a.Invoice.Transactions.Any()),

                VisitId             = a.VisitId
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task MarkNoShowsAsync(int? currentUserId)
    {
        var today = ClinicBookingCalendar.Now.Date;
        var yesterday = today.AddDays(-1);
        var yesterdayEnd = today;

        var appointments = await _appointmentRepository.AsQueryable()
            .Where(a =>
                a.AppointmentDate >= yesterday &&
                a.AppointmentDate < yesterdayEnd &&
                (a.Status == AppointmentStatus.Waiting || a.Status == AppointmentStatus.Skipped))
            .ToListAsync();

        foreach (var appointment in appointments)
        {
            appointment.CloseUnserved();
            appointment.SetLastUpdatedOn(currentUserId);
        }

        await _unitOfWork.Complete();
    }

    public async Task<(bool success, string? errorMessage, int doctorId)> CancelAppointmentAsync(int id, int? currentUserId)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var pendingChange = await _forceOperations.GetPendingAsync(CancellationToken.None);
        var appointment = await _appointmentRepository.AsQueryable()
            .Include(a => a.Invoice)
            .Include(a => a.Doctor)
                .ThenInclude(d => d.Schedules)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
            return (false, _localization[Errors.NotFound].Value, 0);

        var doctorId = appointment.DoctorId;
        if (pendingChange is not null && DateOnly.FromDateTime(appointment.AppointmentDate) >= pendingChange.EffectiveDate)
            return (false, _localization["ClinicBookingForceLocked"].Value, doctorId);

        if (!appointment.CanChangeBooking)
            return (false, _localization[DisplayNames.CannotCancel].Value, doctorId);

        appointment.Invoice?.RequestCancellation(currentUserId);

        appointment.Status = AppointmentStatus.Cancelled;
        appointment.SetLastUpdatedOn(currentUserId);
        await _unitOfWork.Complete();
        await transaction.CommitAsync();

        return (true, null, doctorId);
    }
}
