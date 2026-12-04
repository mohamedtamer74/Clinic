using Clinic.Application.Extensions;

namespace Clinic.Application.Services;

public class PrescriptionService : IPrescriptionService
{
    private static readonly Dictionary<string, string> SortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        [nameof(PrescriptionViewModel.DoctorName)] = "Visit.Doctor.User.Name",
        [nameof(PrescriptionViewModel.PatientName)] = "Visit.Patient.Name",
        [nameof(PrescriptionViewModel.LastAction)] = nameof(Prescription.LastAction),
        [nameof(PrescriptionViewModel.CreateDate)] = nameof(Prescription.CreateDate),
        [nameof(PrescriptionViewModel.VisitDate)] = "Visit.VisitDate"
    };

    private readonly IUnitOfWork _unitOfWork;
    private readonly IBaseRepository<Prescription> _prescriptionRepository;
    private readonly IBaseRepository<Doctor> _doctorRepository;
    private readonly IAppointmentService _appointmentService;

    public PrescriptionService(IBaseRepository<Prescription> prescriptionRepository, IUnitOfWork unitOfWork, IBaseRepository<Doctor> doctorRepository, IAppointmentService appointmentService)
    {
        _prescriptionRepository = prescriptionRepository;
        _unitOfWork = unitOfWork;
        _doctorRepository = doctorRepository;
        _appointmentService = appointmentService;
    }

    public async Task<PagedListResult<PrescriptionViewModel>> GetPagedAsync(GetFilteredDto filters, int? doctorId, int? filterDoctorId, DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default)
    {
        var query = _prescriptionRepository.AsQueryable().AsNoTracking();

        if (doctorId.HasValue)
        {
            query = query.Where(p => p.Visit.DoctorId == doctorId.Value);
        }

        // Filter by doctor
        if (filterDoctorId.HasValue && filterDoctorId.Value > 0)
            query = query.Where(p => p.Visit.DoctorId == filterDoctorId.Value);

        // Filter by date range
        if (fromDate.HasValue)
        {
            var fromDateOnly = fromDate.Value.Date;
            query = query.Where(p => p.Visit.VisitDate >= fromDateOnly);
        }
        if (toDate.HasValue && toDate.Value.Date < DateTime.MaxValue.Date)
        {
            var toDateOnly = toDate.Value.Date.AddDays(1);
            query = query.Where(p => p.Visit.VisitDate < toDateOnly);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var filteredCount = totalCount;
        var search = filters.SearchValue?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(p => p.Visit.Patient.Name.Contains(search) || p.Visit.Doctor.User.Name.Contains(search));
            filteredCount = await query.CountAsync(cancellationToken);
        }

        query = query.ApplySort(filters.SortColumn, filters.SortColumnDirection, SortColumns);

        var items = await query
            .Skip(filters.Skip)
            .Take(filters.PageSize)
            .ProjectToType<PrescriptionViewModel>()
            .ToListAsync(cancellationToken);

        return new PagedListResult<PrescriptionViewModel>
        {
            Items = items,
            FilteredCount = filteredCount,
            TotalCount = totalCount
        };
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

    public async Task<PrescriptionFormViewModel?> GetPrescriptionFormViewModelAsync(int? visitId, CancellationToken cancellationToken = default)
    {
        var visit = await _unitOfWork.Repository<Visit>().AsQueryable().AsNoTracking()
            .Include(v => v.Patient)
            .Include(v => v.Doctor).ThenInclude(d => d.User)
            .Include(v => v.Appointment)
            .FirstOrDefaultAsync(v => v.Id == visitId, cancellationToken);

        if (visit == null)
            return null;

        var viewModel = new PrescriptionFormViewModel
        {
            VisitId = visit.Id,
            PatientName = visit.Patient.Name,
        };

        if (visit.Appointment != null)
        {
            var nextAppointment = await _appointmentService.GetNextAppointmentAsync(visit.Appointment.DoctorId, visit.Appointment.Id, cancellationToken);
            viewModel.NextAppointmentId = nextAppointment?.Id;
        }

        return viewModel;
    }

    public Task<PrescriptionPrintViewModel?> GetPrescriptionPrintViewModelAsync(int prescriptionId, int? doctorId = null, CancellationToken cancellationToken = default)
    {
        return _prescriptionRepository.AsQueryable().AsNoTracking()
            .Where(p => p.Id == prescriptionId && (!doctorId.HasValue || p.Visit.DoctorId == doctorId.Value))
            .Select(p => new PrescriptionPrintViewModel
            {
                DoctorName = p.Visit.Doctor.User.Name,
                SpecialtyName = p.Visit.Doctor.Specialty.Name,
                DoctorPhone = p.Visit.Doctor.User.PhoneNumber,
                DoctorEmail = p.Visit.Doctor.User.Email,
                PatientName = p.Visit.Patient.Name,
                PatientAge = p.Visit.Patient.Age,
                PatientGender = p.Visit.Patient.Gender.ToString(),
                VisitDate = p.Visit.VisitDate,
                Diagnosis = p.Visit.Diagnosis,
                Items = p.Items.OrderBy(item => item.Id).Select(item => new PrescriptionPrintItemViewModel
                {
                    MedicineName = item.MedicineName,
                    Dosage = item.Dosage,
                    Duration = item.Duration,
                    Notes = item.Notes
                }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
    }
}
