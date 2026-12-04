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
        IQueryable<Prescription> query = _prescriptionRepository.AsQueryable().AsNoTracking();
        query = query.Include(p => p.Visit).ThenInclude(v => v.Patient)
            .Include(p => p.Visit).ThenInclude(v => v.Doctor).ThenInclude(d => d.User);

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
        if (toDate.HasValue)
        {
            var toDateOnly = toDate.Value.Date.AddDays(1);
            query = query.Where(p => p.Visit.VisitDate < toDateOnly);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        query = query.ApplySearchWithInt(
             filters.SearchValue,
             null!,
             p => p.Visit.Patient.Name,
             p => p.Visit.Doctor.User.Name);

        var filteredCount = await query.CountAsync(cancellationToken);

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

    public async Task<PrescriptionPrintViewModel?> GetPrescriptionPrintViewModelAsync(int prescriptionId, int? doctorId = null, CancellationToken cancellationToken = default)
    {
        var prescription = await _prescriptionRepository.AsQueryable().AsNoTracking()
            .Include(p => p.Items)
            .Include(p => p.Visit).ThenInclude(v => v.Patient)
            .Include(p => p.Visit).ThenInclude(v => v.Doctor)
                .ThenInclude(d => d.User)
            .Include(p => p.Visit).ThenInclude(v => v.Doctor)
                .ThenInclude(d => d.Specialty)
            .FirstOrDefaultAsync(p => p.Id == prescriptionId && (!doctorId.HasValue || p.Visit.DoctorId == doctorId.Value), cancellationToken);

        if (prescription is null)
            return null;

        var visit   = prescription.Visit;
        var doctor  = visit.Doctor;
        var patient = visit.Patient;

        return new PrescriptionPrintViewModel
        {
            DoctorName    = doctor.User.Name,
            SpecialtyName = doctor.Specialty.Name,
            DoctorPhone   = doctor.User.PhoneNumber,
            DoctorEmail   = doctor.User.Email,

            PatientName   = patient.Name,
            PatientAge    = patient.Age,
            PatientGender = patient.Gender.ToString(),

            VisitDate  = visit.VisitDate,
            Diagnosis  = visit.Diagnosis,

            Items = prescription.Items.Select(i => new PrescriptionPrintItemViewModel
            {
                MedicineName = i.MedicineName,
                Dosage       = i.Dosage,
                Duration     = i.Duration,
                Notes        = i.Notes,
            }).ToList()
        };
    }
}
