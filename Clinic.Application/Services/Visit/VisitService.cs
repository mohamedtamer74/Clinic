using Clinic.Application.Extensions;

namespace Clinic.Application.Services;

public class VisitService : IVisitService
{
    private static readonly Dictionary<string, string> SortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        [nameof(VisitViewModel.VisitDate)] = nameof(Visit.VisitDate),
        [nameof(VisitViewModel.PatientName)] = "Patient.Name",
        [nameof(VisitViewModel.DoctorName)] = "Doctor.User.Name",
        [nameof(VisitViewModel.Diagnosis)] = nameof(Visit.Diagnosis)
    };

    private readonly IBaseRepository<Visit> _visitRepository;
    private readonly IUnitOfWork _unitOfWork;

    public VisitService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
        _visitRepository = unitOfWork.Repository<Visit>();
    }

    public async Task<PagedListResult<VisitViewModel>> GetPagedAsync(
        GetFilteredDto filters,
        int? doctorId,
        bool? isTodayOnly,
        int? filterDoctorId,
        DateTime? fromDate,
        DateTime? toDate, CancellationToken cancellationToken = default)
    {
        var query = _visitRepository.AsQueryable().AsNoTracking()
            .Include(v => v.Patient)
            .Include(v => v.Doctor).ThenInclude(d => d.User)
            .AsQueryable();

        if (doctorId.HasValue)
        {
            query = query.Where(v => v.DoctorId == doctorId.Value);
        }
        else if (filterDoctorId.HasValue && filterDoctorId > 0)
        {
            query = query.Where(v => v.DoctorId == filterDoctorId.Value);
        }

        if (isTodayOnly == true)
        {
            query = query.Where(v => v.VisitDate.Date == DateTime.UtcNow.Date);
        }
        else
        {
            if (fromDate.HasValue)
                query = query.Where(v => v.VisitDate >= fromDate.Value.Date);

            if (toDate.HasValue)
                query = query.Where(v => v.VisitDate < toDate.Value.Date.AddDays(1));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        query = query.ApplySearch(
            filters.SearchValue,
            v => v.Patient.Name,
            v => v.Doctor.User.Name,
            v => v.Diagnosis);

        var filteredCount = await query.CountAsync(cancellationToken);

        query = query.ApplySort(filters.SortColumn, filters.SortColumnDirection, SortColumns);

        var items = await query
            .Skip(filters.Skip)
            .Take(filters.PageSize)
            .Select(v => new VisitViewModel
            {
                Id = v.Id,
                VisitDate = v.VisitDate,
                PatientName = v.Patient.Name,
                DoctorName = v.Doctor.User.Name,
                Diagnosis = v.Diagnosis
            })
            .ToListAsync(cancellationToken);

        return new PagedListResult<VisitViewModel>
        {
            Items = items,
            TotalCount = totalCount,
            FilteredCount = filteredCount
        };
    }

    public async Task<VisitDetailsViewModel?> GetVisitDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        var visit = await _visitRepository.AsQueryable().AsNoTracking()
            .Include(v => v.Patient).ThenInclude(p => p.Contact)
            .Include(v => v.Doctor).ThenInclude(d => d.User)
            .Include(v => v.Prescription!).ThenInclude(p => p.Items)
            .Include(v => v.FollowUp)
            .Include(v => v.Appointment).ThenInclude(a => a.Invoice)
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

        if (visit is null)
            return null;

        var prescription = await _unitOfWork.Repository<Prescription>()
            .AsQueryable().AsNoTracking()
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.VisitId == id, cancellationToken);

        var deviceSessions = await _unitOfWork.Repository<DeviceBooking>().AsQueryable().AsNoTracking()
            .Where(booking => booking.VisitId == id).OrderBy(booking => booking.StartsAt)
            .Select(booking => new VisitDeviceSession(booking.Id, booking.Device.Name, booking.StartsAt, booking.EndsAt,
                booking.Status, booking.Invoice == null ? null : booking.Invoice.Id)).ToListAsync(cancellationToken);

        return new VisitDetailsViewModel
        {
            Id = visit.Id,
            VisitDate = visit.VisitDate,
            Diagnosis = visit.Diagnosis,
            Notes = visit.Notes,

            PatientId = visit.PatientId,
            PatientName = visit.Patient.Name,
            PatientAge = visit.Patient.Age,
            PatientGender = visit.Patient.Gender,
            PatientPhoneNumber = visit.Patient.Contact.PhoneNumber,

            DoctorId = visit.DoctorId,
            DoctorName = visit.Doctor.User.Name,

            FollowUpAllowedDays = visit.FollowUp?.AllowedDays,

            PrescriptionId = prescription?.Id,
            PrescriptionItems = prescription?.Items
                .Select(i => new VisitPrescriptionItemViewModel
                {
                    MedicineName = i.MedicineName,
                    Dosage = i.Dosage,
                    Duration = i.Duration,
                    Notes = i.Notes
                }).ToList() ?? [],

            InvoiceAmount = visit.Appointment?.Invoice?.TotalAmount,
            InvoiceDiscount = visit.Appointment?.Invoice?.Discount,
            InvoiceStatus = visit.Appointment?.Invoice?.Status,

            AppointmentId = visit.AppointmentId,
            DeviceSessions = deviceSessions
        };
    }
}
