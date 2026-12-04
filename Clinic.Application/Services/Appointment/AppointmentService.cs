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

    public AppointmentService(
        IUnitOfWork unitOfWork,
        IStringLocalizer<Appointment> localization,
        IBaseRepository<Visit> visitRepository,
        IBaseRepository<FollowUp> followUpRepository,
        IBaseRepository<DoctorSchedule> scheduleRepository)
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
    }

    public async Task<List<AvailableDayDto>> GetAvailableDaysAsync(int doctorId, CancellationToken cancellationToken = default)
    {
        var doctor = await _doctorRepository.AsQueryable()
            .AsNoTracking()
            .Include(d => d.Schedules)
            .FirstOrDefaultAsync(d => d.Id == doctorId, cancellationToken);

        if (doctor == null || !doctor.Schedules.Any())
            return new List<AvailableDayDto>();

        var availableDays = new List<AvailableDayDto>();
        var now = DateTime.UtcNow;
        var today = now.Date;
        var firstDate = DateOnly.FromDateTime(today);
        var endDate = firstDate.AddDays(30);
        var leaveDates = (await _unitOfWork.Repository<DoctorLeave>().AsQueryable()
            .AsNoTracking()
            .Where(leave => leave.DoctorId == doctorId && leave.Date >= firstDate && leave.Date < endDate)
            .Select(leave => leave.Date)
            .ToListAsync(cancellationToken)).ToHashSet();

        var endExclusive = today.AddDays(30);
        var bookingsPerDay = await _appointmentRepository.AsQueryable()
            .AsNoTracking()
            .Where(a => a.DoctorId == doctorId && a.AppointmentDate >= today &&
                        a.AppointmentDate < endExclusive && a.Status != AppointmentStatus.Cancelled)
            .GroupBy(a => a.AppointmentDate.Date)
            .Select(group => new { Date = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Date, row => row.Count, cancellationToken);

        // Let's check next 30 days for available days
        for (int i = 0; i < 30; i++)
        {
            var checkDate = today.AddDays(i);
            if (leaveDates.Contains(DateOnly.FromDateTime(checkDate)))
                continue;

            var schedule = doctor.Schedules.FirstOrDefault(s => s.DayOfWeek == checkDate.DayOfWeek);
            if (schedule == null)
                continue;
            if (checkDate == today && now.TimeOfDay >= schedule.EndTime)
                continue;

            if (bookingsPerDay.GetValueOrDefault(checkDate) < schedule.MaxPatientsPerDay)
            {
                availableDays.Add(new AvailableDayDto
                {
                    Date = checkDate,
                    FormattedDate = checkDate.ToString("yyyy-MM-dd"),
                    DayName = _localization[checkDate.DayOfWeek.ToString()].Value
                });
            }
        }

        return availableDays;
    }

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
            AppointmentDate = DateTime.UtcNow.Date,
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
        if (viewModel.AppointmentDate.Date < DateTime.UtcNow.Date)
        {
            modelState.AddModelError(nameof(viewModel.AppointmentDate), _localization["InvalidAppointmentDate"]);
            await PopulateSelectListsAsync(viewModel);
            return false;
        }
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

        if (await IsDoctorOnLeaveAsync(doctor.Id, viewModel.AppointmentDate))
        {
            modelState.AddModelError(nameof(viewModel.AppointmentDate), _localization["DoctorOnLeave"]);
            await PopulateSelectListsAsync(viewModel);
            return false;
        }

        // بنتأكد إن الدكتور متاح في اليوم اللي المريض عايز يحجز فيه
        var schedule = doctor.Schedules
            .FirstOrDefault(s => s.DayOfWeek == viewModel.AppointmentDate.DayOfWeek);

        if (schedule is null)
        {
            modelState.AddModelError(nameof(viewModel.AppointmentDate),
                _localization[DisplayNames.DoctorNotAvailable].Value);

            await PopulateSelectListsAsync(viewModel);
            return false;
        }

        // عاوز وانا بحجز لو الحد الاقصي للمرضى في اليوم دا اتعدي، نطلع رسالة ان اليوم دا اتقفل وكمان لو نهايه اليوم دا جه بالنسبه للدكتور ومواعيده نطلع رسالع رساله الدكتور مش موجود
        viewModel.AppointmentDate = viewModel.AppointmentDate.Date;
        var appointmentDate = viewModel.AppointmentDate;
        var today = DateTime.UtcNow.Date;
        var now = DateTime.UtcNow;

        if (appointmentDate.Date == today && now.TimeOfDay >= schedule.EndTime)
        {
            modelState.AddModelError(nameof(viewModel.AppointmentDate),
                _localization[DisplayNames.InvalidAppointmentTime].Value);

            await PopulateSelectListsAsync(viewModel);
            return false;
        }

        var date = viewModel.AppointmentDate.Date;
        var nextDate = date.AddDays(1);

        var appointmentsCount = await _appointmentRepository.AsQueryable()
            .CountAsync(a =>
                a.DoctorId == doctor.Id &&
                a.AppointmentDate >= date &&
                a.AppointmentDate < nextDate &&
                a.Status != AppointmentStatus.Cancelled);

        if (appointmentsCount >= schedule.MaxPatientsPerDay)
        {
            modelState.AddModelError(nameof(viewModel.AppointmentDate),
                _localization[DisplayNames.ReachedMaximumLimit].Value);
            await PopulateSelectListsAsync(viewModel);
            return false;
        }

        // لو كل حاجة تمام، نحدد نوع الموعد (جديد أو متابعة)
        var type = await GetAppointmentTypeAsync(
            viewModel.PatientId,
            viewModel.DoctorId,
            viewModel.AppointmentDate);

        if (type == AppointmentType.New)
            totalAmount += doctor.ExaminationPrice;
        else if (type == AppointmentType.FollowUp)
            totalAmount += doctor.FollowUpPrice;

        var appointment = new Appointment
        {
            PatientId = viewModel.PatientId,
            ContactId = viewModel.ContactId,
            DoctorId = viewModel.DoctorId,
            AppointmentDate = viewModel.AppointmentDate,
            Type = type,
            Status = AppointmentStatus.Booked,
            QueueNumber = 0, // Queue number assigned only at check-in
            Invoice = new Invoice
            {
                TotalAmount = totalAmount,
                PatientId = patient.Id
            }
        };

        appointment.SetCreatedOn(currentUserId);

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
            AppointmentDate = appointment.AppointmentDate
        };
        await PopulateSelectListsAsync(model, cancellationToken);
        return model;
    }

    public async Task<bool> RescheduleAppointmentAsync(AppointmentFormViewModel model, int? userId, ModelStateDictionary modelState)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var appointment = await _appointmentRepository.AsQueryable().Include(a => a.Invoice)
            .FirstOrDefaultAsync(a => a.Id == model.Id);
        var doctor = await _doctorRepository.AsQueryable().Include(d => d.Schedules)
            .FirstOrDefaultAsync(d => d.Id == model.DoctorId);
        var date = model.AppointmentDate.Date;
        var schedule = doctor?.Schedules.FirstOrDefault(s => s.DayOfWeek == date.DayOfWeek);
        string? error = null;
        if (appointment == null || !appointment.CanChangeBooking || appointment.Invoice == null ||
            appointment.Invoice.Status == InvoiceStatus.RefundPending)
            error = "CannotReschedule";
        else if (appointment.Version != model.Version)
            error = "WorkflowChanged";
        else if (date < DateTime.UtcNow.Date || schedule == null ||
            (date == DateTime.UtcNow.Date && DateTime.UtcNow.TimeOfDay >= schedule.EndTime))
            error = "InvalidAppointmentDate";
        else if (await IsDoctorOnLeaveAsync(model.DoctorId, date))
            error = "DoctorOnLeave";
        else if (appointment.DoctorId == model.DoctorId && appointment.AppointmentDate.Date == date)
            error = "ChooseDifferentAppointment";
        else if (await _appointmentRepository.AsQueryable().CountAsync(a => a.Id != appointment.Id &&
            a.DoctorId == model.DoctorId && a.AppointmentDate >= date && a.AppointmentDate < date.AddDays(1) &&
            a.Status != AppointmentStatus.Cancelled) >= schedule.MaxPatientsPerDay)
            error = DisplayNames.ReachedMaximumLimit;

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

        var type = await GetAppointmentTypeAsync(appointment!.PatientId, model.DoctorId, date);
        var amount = type == AppointmentType.New ? doctor!.ExaminationPrice : doctor!.FollowUpPrice;
        if ((appointment.Invoice!.Discount ?? 0m) > amount)
        {
            modelState.AddModelError(string.Empty, _localization["DiscountExceedsNewPrice"]);
            model.PatientId = appointment.PatientId;
            model.ContactId = appointment.ContactId;
            await PopulateSelectListsAsync(model);
            return false;
        }
        appointment.DoctorId = model.DoctorId;
        appointment.AppointmentDate = date;
        appointment.Type = type;
        appointment.Status = AppointmentStatus.Booked;
        appointment.QueueNumber = 0;
        appointment.CheckInTime = null;
        appointment.Invoice.TotalAmount = amount;
        appointment.Invoice.RefreshStatus();
        appointment.Invoice.SetLastUpdatedOn(userId);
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
            var today = DateTime.UtcNow.Date;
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

        var now = DateTime.UtcNow;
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

    
    private Task<bool> IsDoctorOnLeaveAsync(int doctorId, DateTime date)
    {
        var leaveDate = DateOnly.FromDateTime(date);
        return _unitOfWork.Repository<DoctorLeave>().AsQueryable()
            .AnyAsync(leave => leave.DoctorId == doctorId && leave.Date == leaveDate);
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
        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);

        var nextAppointment = await _appointmentRepository.AsQueryable().AsNoTracking()
            .Where(a =>
                a.DoctorId == doctorId &&
                a.Id != excludeAppointmentId &&
                a.AppointmentDate >= today &&
                a.AppointmentDate < tomorrow &&
                a.Status == AppointmentStatus.Waiting)
            .OrderBy(a => a.QueueNumber)
            .FirstOrDefaultAsync(cancellationToken);

        return nextAppointment;
    }

    public async Task<Appointment?> CallNextPatientAsync(int doctorId, int? currentUserId)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var today = DateTime.UtcNow.Date;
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
            .OrderBy(a => a.QueueNumber)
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
            a.Id == appointmentId && a.DoctorId == doctorId && a.AppointmentDate.Date == DateTime.UtcNow.Date);
        if (appointment == null || appointment.Status != AppointmentStatus.Skipped ||
            await _appointmentRepository.AsQueryable().AnyAsync(a => a.DoctorId == doctorId && a.AppointmentDate.Date == DateTime.UtcNow.Date && a.Status == AppointmentStatus.InProgress))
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
        var today = DateTime.UtcNow.Date;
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
            .ThenBy(a => a.QueueNumber)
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
        var today = DateTime.UtcNow.Date;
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
        var appointment = await _appointmentRepository.AsQueryable()
            .Include(a => a.Invoice)
            .Include(a => a.Doctor)
                .ThenInclude(d => d.Schedules)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
            return (false, _localization[Errors.NotFound].Value, 0);

        var doctorId = appointment.DoctorId;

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
