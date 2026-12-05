using Clinic.Application.Extensions;

namespace Clinic.Application.Services;

public class DoctorService : IDoctorService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBaseRepository<Doctor> _doctorRepository;
    private readonly IBaseRepository<DoctorSchedule> _doctorScheduleRepository;
    private readonly IBaseRepository<Specialty> _specialtyRepository;
    private readonly UserManager<User> _userManager;
    private readonly IStringLocalizer<Doctor> _localization;

    public DoctorService(
        IUnitOfWork unitOfWork,
        IBaseRepository<DoctorSchedule> doctorScheduleRepository,
        IBaseRepository<Specialty> specialtyRepository,
        UserManager<User> userManager,
        IStringLocalizer<Doctor> localization)
    {
        _unitOfWork = unitOfWork;
        _doctorRepository = _unitOfWork.Repository<Doctor>();
        _doctorScheduleRepository = doctorScheduleRepository;
        _specialtyRepository = specialtyRepository;
        _userManager = userManager;
        _localization = localization;
    }

    public async Task<List<SelectListItem>> GetSpecialtiesSelectListAsync(CancellationToken cancellationToken = default)
    {
        return await _specialtyRepository.AsQueryable().AsNoTracking()
            .Where(s => s.LastAction != LastActionName.Delete)
            .ProjectToType<SelectListItem>()
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> CreateDoctorAsync(DoctorFormViewModel viewModel, int? currentUserId, ModelStateDictionary modelState)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        if (!await PrepareFormAsync(viewModel, isCreate: true, modelState))
            return false;

        var user = new User
        {
            Name = viewModel.Name,
            UserName = viewModel.UserName,
            PhoneNumber = viewModel.PhoneNumber
        };
        user.SetCreatedOn(currentUserId);

        var createResult = await _userManager.CreateAsync(user, viewModel.Password!);
        if (!createResult.Succeeded)
        {
            AddIdentityErrors(createResult, modelState);
            viewModel.Specialties = await GetSpecialtiesSelectListAsync();
            return false;
        }

        var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Doctor);
        if (!roleResult.Succeeded)
        {
            modelState.AddModelError(string.Empty, _localization["UserRoleAssignmentFailed"].Value);
            viewModel.Specialties = await GetSpecialtiesSelectListAsync();
            return false;
        }

        var doctor = BuildDoctorEntity(viewModel, user.Id);
        doctor.SetCreatedOn(currentUserId);
        await _doctorRepository.AddAsync(doctor);
        await _unitOfWork.Complete();
        await transaction.CommitAsync();

        return true;
    }

    public async Task<bool?> EditDoctorAsync(DoctorFormViewModel viewModel, int? currentUserId, ModelStateDictionary modelState)
    {
        if (!viewModel.Id.HasValue)
            return null;

        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var doctor = await _doctorRepository.AsQueryable()
            .Include(d => d.User)
            .Include(d => d.Schedules)
            .FirstOrDefaultAsync(d => d.Id == viewModel.Id);

        if (doctor is null)
            return null;

        viewModel.UserId = doctor.UserId;
        if (!await PrepareFormAsync(viewModel, isCreate: false, modelState))
            return false;

        doctor.User.Name = viewModel.Name;
        doctor.User.UserName = viewModel.UserName;
        doctor.User.PhoneNumber = viewModel.PhoneNumber;
        doctor.User.SetLastUpdatedOn(currentUserId);

        var updateResult = string.IsNullOrWhiteSpace(viewModel.Password)
            ? await _userManager.UpdateAsync(doctor.User)
            : await _userManager.ResetPasswordAsync(doctor.User,
                await _userManager.GeneratePasswordResetTokenAsync(doctor.User), viewModel.Password);
        if (!updateResult.Succeeded)
        {
            AddIdentityErrors(updateResult, modelState);
            viewModel.Specialties = await GetSpecialtiesSelectListAsync();
            return false;
        }

        doctor.SpecialtyId = viewModel.SelectSpecialty;
        doctor.ExaminationPrice = viewModel.ExaminationPrice;
        doctor.FollowUpPrice = viewModel.FollowUpPrice;
        doctor.SetLastUpdatedOn(currentUserId);

        await ReplaceSchedulesAsync(doctor, viewModel, currentUserId);
        await _unitOfWork.Complete();
        await transaction.CommitAsync();

        return true;
    }

    public async Task<SchedulesOffcanvasViewModel> GetSchedulesViewModelAsync(int id, CancellationToken cancellationToken = default)
    {
        var schedules = await _doctorScheduleRepository.AsQueryable().AsNoTracking()
            .Where(s => s.DoctorId == id)
            .OrderBy(s => s.DayOfWeek)
            .Select(s => new ScheduleItemViewModel
            {
                Id = s.Id,
                WeekDay = (int)s.DayOfWeek,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                MaxPatientsPerDay = s.MaxPatientsPerDay
            })
            .ToListAsync(cancellationToken);

        return new SchedulesOffcanvasViewModel { DoctorId = id, Schedules = schedules };
    }

    public async Task<LeavesOffcanvasViewModel?> GetLeavesViewModelAsync(int id, CancellationToken cancellationToken = default)
    {
        if (!await _doctorRepository.AsQueryable().AsNoTracking().AnyAsync(d => d.Id == id, cancellationToken))
            return null;

        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var leaves = await _unitOfWork.Repository<DoctorLeave>().AsQueryable().AsNoTracking()
            .Where(leave => leave.DoctorId == id && leave.Date >= today)
            .OrderBy(leave => leave.Date)
            .ProjectToType<DoctorLeaveItemViewModel>()
            .ToListAsync(cancellationToken);

        return new LeavesOffcanvasViewModel { DoctorId = id, Leaves = leaves };
    }

    public async Task<DoctorCalendarViewModel?> GetCalendarAsync(int doctorId, DateOnly weekStart, CancellationToken cancellationToken)
    {
        var weekEnd = weekStart.AddDays(6);
        var doctor = await _doctorRepository.AsQueryable().AsNoTracking().AsSplitQuery()
            .Where(d => d.Id == doctorId)
            .Select(d => new
            {
                d.User.Name,
                Shifts = d.Schedules.OrderBy(s => s.StartTime)
                    .Select(s => new DoctorCalendarShift(s.DayOfWeek, s.StartTime, s.EndTime, s.MaxPatientsPerDay)).ToList(),
                Leave = d.Leaves.Where(l => l.Date >= weekStart && l.Date <= weekEnd).Select(l => l.Date).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (doctor is null)
            return null;

        var days = Enumerable.Range(0, 7).Select(weekStart.AddDays)
            .Select(date => new DoctorCalendarDay(date, doctor.Leave.Contains(date),
                doctor.Shifts.Where(s => s.DayOfWeek == date.DayOfWeek).ToList()))
            .ToList();
        return new DoctorCalendarViewModel(doctorId, doctor.Name, weekStart, days);
    }

    public async Task<(bool Success, string Message)> AddLeaveAsync(DoctorLeaveFormViewModel viewModel, int? currentUserId)
    {
        if (viewModel.Date is not { } date || date < DateOnly.FromDateTime(DateTime.UtcNow.Date))
            return (false, _localization["InvalidDoctorLeaveDate"]);

        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        if (!await _doctorRepository.AsQueryable().AnyAsync(d => d.Id == viewModel.DoctorId))
            return (false, _localization[Errors.NotFound]);

        var repository = _unitOfWork.Repository<DoctorLeave>();
        if (await repository.AsQueryable().AnyAsync(leave => leave.DoctorId == viewModel.DoctorId && leave.Date == date))
            return (false, _localization["DoctorLeaveAlreadyExists"]);

        var leave = new DoctorLeave { DoctorId = viewModel.DoctorId, Date = date };
        leave.SetCreatedOn(currentUserId);
        await repository.AddAsync(leave);
        await _unitOfWork.Complete();
        await transaction.CommitAsync();
        return (true, string.Empty);
    }

    public async Task<(bool Success, string Message)> DeleteLeaveAsync(int id)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var repository = _unitOfWork.Repository<DoctorLeave>();
        var leave = await repository.GetAsync(leave => leave.Id == id);
        if (leave is null)
            return (false, _localization[Errors.NotFound]);

        if (leave.Date < DateOnly.FromDateTime(DateTime.UtcNow.Date))
            return (false, _localization["InvalidDoctorLeaveDate"]);

        repository.Delete(leave);
        await _unitOfWork.Complete();
        await transaction.CommitAsync();
        return (true, string.Empty);
    }

    public async Task<(bool Success, string Message)> AddScheduleAsync(AddScheduleRequest request, int? currentUserId)
    {
        // Basic validation
        if (request.WeekDay < 0 || request.WeekDay > 6)
            return (false, "يوم غير صالح");

        if (request.StartTime >= request.EndTime)
            return (false, "وقت البداية يجب أن يكون قبل وقت النهاية");

        if (request.MaxPatientsPerDay <= 0)
            return (false, "عدد المرضى يجب أن يكون أكبر من صفر");

        // Check duplicate day for same doctor
        var exists = await _doctorScheduleRepository.AsQueryable()
            .AnyAsync(s => s.DoctorId == request.DoctorId && s.DayOfWeek == (DayOfWeek)request.WeekDay);

        if (exists)
            return (false, $"يوجد بالفعل ميعاد لهذا الطبيب يوم {_localization[((DayOfWeek)request.WeekDay).ToString()].Value}");

        // Check conflict with other doctors in the same specialty
        var specialtyId = await _doctorRepository.AsQueryable()
            .Where(d => d.Id == request.DoctorId)
            .Select(d => d.SpecialtyId)
            .FirstOrDefaultAsync();

        var conflict = await _doctorScheduleRepository.AsQueryable()
            .Include(s => s.Doctor)
            .AnyAsync(s =>
                s.DoctorId != request.DoctorId &&
                s.Doctor.SpecialtyId == specialtyId &&
                s.DayOfWeek == (DayOfWeek)request.WeekDay &&
                s.StartTime < request.EndTime &&
                s.EndTime > request.StartTime);

        if (conflict)
            return (false, "يتعارض هذا الميعاد مع طبيب آخر بنفس التخصص");

        var entity = new DoctorSchedule
        {
            DoctorId = request.DoctorId,
            DayOfWeek = (DayOfWeek)request.WeekDay,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            MaxPatientsPerDay = request.MaxPatientsPerDay
        };
        entity.SetCreatedOn(currentUserId);

        await _doctorScheduleRepository.AddAsync(entity);
        await _unitOfWork.Complete();

        return (true, string.Empty);
    }

    public async Task<(bool Success, string Message)> DeleteScheduleAsync(int id)
    {
        var deleted = await _doctorScheduleRepository.AsQueryable()
            .Where(s => s.Id == id)
            .ExecuteDeleteAsync();

        if (deleted == 0)
            return (false, _localization[Errors.NotFound].Value);

        return (true, string.Empty);
    }

    public async Task<DoctorDetailsViewModel?> GetDoctorDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        var doctor = await _doctorRepository.AsQueryable().AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .Include(d => d.Schedules)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (doctor is null)
            return null;

        return doctor.Adapt<DoctorDetailsViewModel>();
    }

    public async Task<int?> GetDoctorIdByUserIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        var doctor = await _doctorRepository.AsQueryable().AsNoTracking()
            .Where(d => d.UserId == userId)
            .FirstOrDefaultAsync(cancellationToken);
        return doctor?.Id;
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

    public async Task<DoctorViewModel?> DeleteDoctorAsync(int id, int? currentUserId)
    {
        var doctor = await _doctorRepository.AsQueryable()
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (doctor is null)
            return null;

        _doctorRepository.Delete(doctor);
        await _userManager.Users.AsQueryable().IncludeSoftDeleted()
            .SoftDeleteAsync(doctor.UserId, currentUserId ?? 0);
        await _unitOfWork.Complete();

        var view = await _doctorRepository.AsQueryable(includeSoftDeleted: true)
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .Where(x => x.Id == id)
            .ProjectToType<DoctorViewModel>()
            .FirstOrDefaultAsync();

        return view;
    }

    public async Task<DoctorViewModel?> RestoreDoctorAsync(int id, int? currentUserId)
    {
        var doctor = await _doctorRepository.AsQueryable(includeSoftDeleted: true)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (doctor is null)
            return null;

        await _doctorRepository.AsQueryable(includeSoftDeleted: true).RestoreAsync(id, currentUserId ?? 0);
        await _userManager.Users.AsQueryable().IncludeSoftDeleted().RestoreAsync(doctor.UserId, currentUserId ?? 0);

        var view = await _doctorRepository.AsQueryable()
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .Where(x => x.Id == id)
            .ProjectToType<DoctorViewModel>()
            .FirstOrDefaultAsync();

        return view;
    }

    private async Task<bool> PrepareFormAsync(DoctorFormViewModel viewModel, bool isCreate, ModelStateDictionary modelState)
    {
        if (isCreate && string.IsNullOrWhiteSpace(viewModel.Password))
            modelState.AddModelError(nameof(viewModel.Password), _localization[Errors.RequiredField].Value);

        var specialtyExists = await _specialtyRepository.AsQueryable().AsNoTracking()
            .AnyAsync(specialty => specialty.Id == viewModel.SelectSpecialty);
        if (!specialtyExists)
            modelState.AddModelError(nameof(viewModel.SelectSpecialty), _localization["DoctorSpecialtyUnavailable"].Value);

        var schedules = viewModel.DoctorSchedules;
        if (schedules.Count == 0)
            modelState.AddModelError(nameof(viewModel.DoctorSchedules), _localization["AtLeastOneScheduleRequired"].Value);
        else if (schedules.Any(schedule => !Enum.IsDefined((DayOfWeek)schedule.WeekDay) ||
                     schedule.StartTime < TimeSpan.Zero || schedule.EndTime >= TimeSpan.FromDays(1) ||
                     schedule.StartTime >= schedule.EndTime || schedule.MaxPatientsPerDay <= 0) ||
                 schedules.Select(schedule => schedule.WeekDay).Distinct().Count() != schedules.Count)
            modelState.AddModelError(nameof(viewModel.DoctorSchedules), _localization["DoctorScheduleInvalid"].Value);

        if (modelState.IsValid)
            await ValidateScheduleConflictsAsync(viewModel, modelState);

        if (!modelState.IsValid)
            viewModel.Specialties = await GetSpecialtiesSelectListAsync();

        return modelState.IsValid;
    }

    private void AddIdentityErrors(IdentityResult result, ModelStateDictionary modelState)
    {
        foreach (var error in result.Errors)
        {
            var field = error.Code switch
            {
                nameof(IdentityErrorDescriber.InvalidUserName) or nameof(IdentityErrorDescriber.DuplicateUserName) => nameof(DoctorFormViewModel.UserName),
                _ when error.Code.StartsWith("Password", StringComparison.Ordinal) => nameof(DoctorFormViewModel.Password),
                _ => string.Empty
            };
            var message = error.Code switch
            {
                nameof(IdentityErrorDescriber.PasswordTooShort) => _localization[error.Code, _userManager.Options.Password.RequiredLength],
                nameof(IdentityErrorDescriber.PasswordRequiresUniqueChars) => _localization[error.Code, _userManager.Options.Password.RequiredUniqueChars],
                _ => _localization[error.Code]
            };
            modelState.AddModelError(field, message.ResourceNotFound ? error.Description : message.Value);
        }
    }

    private async Task<bool> ValidateScheduleConflictsAsync(DoctorFormViewModel viewModel, ModelStateDictionary modelState)
    {
        var query = _doctorScheduleRepository.AsQueryable()
            .Include(x => x.Doctor)
            .Where(ds => ds.Doctor.SpecialtyId == viewModel.SelectSpecialty);

        if (viewModel.Id.HasValue)
            query = query.Where(ds => ds.DoctorId != viewModel.Id.Value);

        var existingSchedules = await query.ToListAsync();

        foreach (var newSchedule in viewModel.DoctorSchedules)
        {
            var day = (DayOfWeek)newSchedule.WeekDay;

            var conflictingSchedule = existingSchedules.Any(s =>
                s.DayOfWeek == day &&
                s.StartTime < newSchedule.EndTime &&
                s.EndTime > newSchedule.StartTime);

            if (conflictingSchedule)
            {
                modelState.AddModelError(string.Empty,
                    $"تعارض في المواعيد يوم {_localization[day.ToString()].Value}: يتداخل مع جدول طبيب آخر بنفس التخصص.");
                return false;
            }
        }

        return true;
    }

    private Doctor BuildDoctorEntity(DoctorFormViewModel viewModel, int userId)
    {
        return new Doctor
        {
            UserId = userId,
            SpecialtyId = viewModel.SelectSpecialty,
            FollowUpPrice = viewModel.FollowUpPrice,
            ExaminationPrice = viewModel.ExaminationPrice,
            Schedules = viewModel.DoctorSchedules.Select(s => new DoctorSchedule
            {
                DayOfWeek = (DayOfWeek)s.WeekDay,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                MaxPatientsPerDay = s.MaxPatientsPerDay
            }).ToList()
        };
    }

    private async Task ReplaceSchedulesAsync(Doctor doctor, DoctorFormViewModel viewModel, int? currentUserId)
    {
        // Use direct delete query to avoid EF change-tracking interference
        await _doctorScheduleRepository.AsQueryable()
            .Where(s => s.DoctorId == doctor.Id)
            .ExecuteDeleteAsync();

        foreach (var schedule in viewModel.DoctorSchedules)
        {
            var entity = schedule.Adapt<DoctorSchedule>();
            entity.DoctorId = doctor.Id;
            entity.SetCreatedOn(currentUserId);
            await _doctorScheduleRepository.AddAsync(entity);
        }
    }

    private List<string> ValidateDoctor(DoctorFormViewModel vm)
    {
        var errors = new List<string>();

        if (vm.SelectSpecialty <= 0)
            errors.Add("Specialty is required");

        if (vm.ExaminationPrice <= 0)
            errors.Add("Examination price must be greater than 0");

        if (vm.FollowUpPrice <= 0)
            errors.Add("Follow up price must be greater than 0");

        if (!vm.DoctorSchedules.Any())
            errors.Add("At least one schedule is required");
        else
        {
            var duplicatedDays = vm.DoctorSchedules
                .GroupBy(s => s.WeekDay)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key);

            if (duplicatedDays.Any())
                errors.Add("Duplicate days are not allowed");

            foreach (var s in vm.DoctorSchedules)
            {
                if (s.StartTime >= s.EndTime)
                    errors.Add($"Invalid time range for day {s.WeekDay}");
            }
        }

        return errors;
    }
}
