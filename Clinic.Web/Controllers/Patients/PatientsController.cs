using Clinic.Controllers.Common;
using Clinic.Web.Extensions;
using Clinic.Web.Middlewares;
using Clinic.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Web.Controllers;

[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
public class PatientsController : BaseController<Patient, PatientViewModel, PatientFormViewModel>
{

    private readonly IBaseRepository<Contact> _contactRepository;
    private readonly IPatientService _patientService;
    private readonly ClinicPortalScope _portal;
    private readonly IClinicSubscriptionAccess _subscriptionAccess;

    public PatientsController(
        IServiceProvider _serviceProvider,
        IStringLocalizer<Patient> localization,
        IBaseRepository<Contact> contactRepository,
        IPatientService patientService,
        ClinicPortalScope portal, IClinicSubscriptionAccess subscriptionAccess) : base(_serviceProvider, localization)
    {
        _contactRepository = contactRepository;
        _patientService = patientService;
        _portal = portal;
        _subscriptionAccess = subscriptionAccess;
    }

    public override Task<IActionResult> Index() => Task.FromResult<IActionResult>(View());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> List([FromForm] IFormCollection form)
    {
        var filters = form.GetFilters();
        var result = await _patientService.GetPagedAsync(filters, HttpContext.RequestAborted,
            includeSoftDeleted: _portal.Enabled && User.IsInRole(AppRoles.Admin));

        var rows = new List<string>();
        foreach (var patient in result.Items)
            rows.Add(await this.RenderPartialViewAsync(viewName: "_Row", model: patient));

        return Json(new DataTablesResultViewModel
        {
            Draw = int.Parse(form["draw"]!),
            RecordsTotal = result.TotalCount,
            RecordsFiltered = result.FilteredCount,
            Data = rows
        });
    }

    [HttpGet("Patients/Create/{phoneNumber?}")]
    public IActionResult Create(string? phoneNumber)
    {
        var viewModel = new PatientFormViewModel
        {
            PhoneNumber = phoneNumber?.Trim() ?? string.Empty,
            Genders = GetGenderSelectList()
        };

        return View(AppFormsName.Form, viewModel);
    }

    public override async Task<IActionResult> Create(PatientFormViewModel formView)
    {
        formView.PhoneNumber = formView.PhoneNumber?.Trim() ?? string.Empty;

        if (!ModelState.IsValid)
        {
            formView.Genders = GetGenderSelectList();
            return View(AppFormsName.Form, formView);
        }

        var patient = new Patient
        {
            ClinicId = _portal.ClinicId.GetValueOrDefault(),
            Name = formView.Name,
            Age = formView.Age,
            Gender = formView.Gender,
            Contact = await GetOrCreateContactAsync(formView.PhoneNumber)
        };
        patient.SetCreatedOn(User.GetUserId());

        await _baseRepository.AddAsync(patient);
        await _unitOfWork.Complete();

        var canBook = await _subscriptionAccess.GetAsync(ClinicPlanModule.Appointments, HttpContext.RequestAborted) == ClinicModuleAccess.Full;
        return _portal.Enabled && !canBook
            ? RedirectToAction(nameof(Details), new { id = patient.Id })
            : RedirectToAction(ActionName.Create, ControllerName.Appointments, new { patientId = patient.Id, contactId = patient.ContactId });
    }


    public override async Task<IActionResult> Edit(int id)
    {
        var patient = await _baseRepository
            .AsQueryable().AsNoTracking()
            .ProjectToType<PatientFormViewModel>()
            .FirstOrDefaultAsync(p => p.Id == id, HttpContext.RequestAborted);
        if (patient is null)
        {
            return NotFound();
        }

        patient.Genders = GetGenderSelectList();

        return View(AppFormsName.Form, patient);
    }

    [HttpPost]
    public override async Task<IActionResult> Edit(PatientFormViewModel formView)
    {
        if (!ModelState.IsValid)
        {
            formView.Genders = GetGenderSelectList();
            return View(AppFormsName.Form, formView);
        }

        var patient = await _baseRepository.AsQueryable().Include(p => p.Contact)
            .FirstOrDefaultAsync(p => p.Id == formView.Id, HttpContext.RequestAborted);
        if (patient is null)
            return NotFound();

        patient.Name = formView.Name;
        patient.Age = formView.Age;
        patient.Gender = formView.Gender;
        var phone = formView.PhoneNumber.Trim();
        if (patient.Contact.PhoneNumber != phone)
            patient.Contact = await GetOrCreateContactAsync(phone);

        await _unitOfWork.Complete();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    public override Task<IActionResult> Delete(int id) => base.Delete(id);

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    public override Task<IActionResult> Restore(int id) => base.Restore(id);

    [HttpGet]
    public override async Task<IActionResult> Details(int id)
    {
        var viewModel = await LoadPatientDetailsAsync(id);
        if (viewModel is null)
            return NotFound();

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> DetailsPartial(int id)
    {
        var viewModel = await LoadPatientDetailsAsync(id);
        if (viewModel is null)
            return NotFound();

        return PartialView(nameof(Details), viewModel);
    }

    private async Task<PatientDetailsViewModel?> LoadPatientDetailsAsync(int id)
    {
        var medical = await _subscriptionAccess.GetAsync(ClinicPlanModule.ClinicalRecords, HttpContext.RequestAborted);
        return await _patientService.GetPatientDetailsAsync(id, HttpContext.RequestAborted, medical != ClinicModuleAccess.None);
    }

    private async Task<Contact> GetOrCreateContactAsync(string phone)
    {
        var contact = await _contactRepository.AsQueryable()
            .Where(c => c.PhoneNumber == phone).OrderBy(c => c.Id)
            .FirstOrDefaultAsync(HttpContext.RequestAborted);
        return contact ?? new Contact { ClinicId = _portal.ClinicId.GetValueOrDefault(), PhoneNumber = phone };
    }

    private List<SelectListItem> GetGenderSelectList()
    {
        return Enum.GetValues<Gender>()
            .Select(g => new SelectListItem
            {
                Value = ((int)g).ToString(),
                Text = _localization[g.ToString()].Value
            })
            .ToList();
    }

}
