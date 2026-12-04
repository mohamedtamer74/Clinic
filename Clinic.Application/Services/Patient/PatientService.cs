using Clinic.Application.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Application.Services;

public class PatientService : IPatientService
{
    private static readonly Dictionary<string, string> SortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        [nameof(PatientViewModel.Name)] = nameof(Patient.Name),
        [nameof(PatientViewModel.PhoneNumber)] = "Contact.PhoneNumber",
        [nameof(PatientViewModel.Age)] = nameof(Patient.Age),
        [nameof(PatientViewModel.Gender)] = nameof(Patient.Gender),
        [nameof(PatientViewModel.LastAction)] = nameof(Patient.LastAction)
    };

    private readonly IBaseRepository<Patient> _patientRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PatientService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
        _patientRepository = unitOfWork.Repository<Patient>();
    }

    public async Task<PagedListResult<PatientViewModel>> GetPagedAsync(GetFilteredDto filters, CancellationToken cancellationToken = default)
    {
        var query = _patientRepository.AsQueryable().AsNoTracking();

        var totalCount = await query.CountAsync(cancellationToken);
        query = query.ApplySearchWithInt(
            filters.SearchValue,
            p => p.Age,
            p => p.Name,
            p => p.Contact.PhoneNumber);

        var filteredCount = await query.CountAsync(cancellationToken);
        query = query.ApplySort(filters.SortColumn, filters.SortColumnDirection, SortColumns);

        var items = await query
            .Skip(filters.Skip)
            .Take(filters.PageSize)
            .ProjectToType<PatientViewModel>()
            .ToListAsync(cancellationToken);

        return new PagedListResult<PatientViewModel>
        {
            Items = items,
            FilteredCount = filteredCount,
            TotalCount = totalCount
        };
    }
    
    public async Task<PatientDetailsViewModel?> GetPatientDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        var patient = await GetPatientWithDetailsAsync(id, cancellationToken);

        if (patient is null)
            return null;

        var followUps = await GetFollowUpsDictionaryAsync(patient.Visits, cancellationToken);

        var model = patient.Adapt<PatientDetailsViewModel>();

        foreach (var sibling in model.RelatedPatients)
        {
            sibling.IsCurrent = sibling.Id == model.Id;
        }

        foreach (var visit in model.Visits)
        {
            visit.FollowUpAllowedDays = followUps.GetValueOrDefault(visit.Id);
        }

        return model;
    }
    
    private async Task<Dictionary<int, int>> GetFollowUpsDictionaryAsync(IEnumerable<Visit> visits, CancellationToken cancellationToken = default)
    {
        var visitIds = visits.Select(v => v.Id).ToList();

        if (!visitIds.Any())
            return [];

        return await _unitOfWork.Repository<FollowUp>()
            .AsQueryable().AsNoTracking()
            .Where(f => visitIds.Contains(f.VisitId))
            .ToDictionaryAsync(f => f.VisitId, f => f.AllowedDays, cancellationToken);
    }
    //هنا هجسب مريض واحد بكل حاجته
    private async Task<Patient?> GetPatientWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _patientRepository.AsQueryable().AsNoTrackingWithIdentityResolution().AsSplitQuery()
            .Include(p => p.Contact)
                .ThenInclude(c => c.Patients)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Doctor)
                    .ThenInclude(d => d.User)
            .Include(p => p.Visits)
                .ThenInclude(v => v.Doctor)
                    .ThenInclude(d => d.User)
            .Include(p => p.Visits)
                .ThenInclude(v => v.Prescription!)
                    .ThenInclude(pr => pr.Items)
            .Include(p => p.Visits)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

}
