using Clinic.Controllers.Common;
using Clinic.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Web.Controllers;

[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Assistant}")]
public class PatientsController : BaseController<Patient, PatientViewModel, PatientFormViewModel>
{

    private readonly IBaseRepository<Contact> _contactRepository;
    private readonly IPatientService _patientService;

    public PatientsController(
        IServiceProvider _serviceProvider,
        IStringLocalizer<Patient> localization,
        IBaseRepository<Contact> contactRepository,
        IPatientService patientService) : base(_serviceProvider, localization)
    {
        _contactRepository = contactRepository;
        _patientService = patientService;
    }

    public override Task<IActionResult> Index() => Task.FromResult<IActionResult>(View());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> List([FromForm] IFormCollection form)
    {
        var filters = form.GetFilters();
        var result = await _patientService.GetPagedAsync(filters, cancellationToken: HttpContext.RequestAborted);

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

        // Create (or reuse) Contact by phone number
        var contact = await _contactRepository.AsQueryable()
            .FirstOrDefaultAsync(c => c.PhoneNumber == formView.PhoneNumber);

        if (contact is null)
        {
            contact = new Contact { PhoneNumber = formView.PhoneNumber };
            contact.SetCreatedOn(User.GetUserId());
            await _contactRepository.AddAsync(contact);
            await _unitOfWork.Complete();
        }

        var patient = new Patient
        {
            Name = formView.Name,
            Age = formView.Age,
            Gender = formView.Gender,
            ContactId = contact.Id
        };
        patient.SetCreatedOn(User.GetUserId());

        await _baseRepository.AddAsync(patient);
        await _unitOfWork.Complete();

        return RedirectToAction(ActionName.Create, ControllerName.Appointments, new { patientId = patient.Id, contactId = contact.Id });
    }


    public override async Task<IActionResult> Edit(int id)
    {
        var patient = await _baseRepository
            .AsQueryable()
            .Include(p => p.Contact)
            .ProjectToType<PatientFormViewModel>()
            .FirstOrDefaultAsync(p => p.Id == id);
        if (patient is null)
        {
            return NotFound();
        }

        patient.Genders = GetGenderSelectList();

        return View(AppFormsName.Form, patient);
    }
    [HttpGet]
    public override async Task<IActionResult> Details(int id)
    {
        var viewModel = await _patientService.GetPatientDetailsAsync(id, cancellationToken: HttpContext.RequestAborted);
        if (viewModel is null)
            return NotFound();

        return View(viewModel);
    }

    public async Task<IActionResult> DetailsPartial(int id)
    {
        var viewModel = await _patientService.GetPatientDetailsAsync(id, cancellationToken: HttpContext.RequestAborted);
        if (viewModel is null)
            return NotFound();

        return PartialView("_DetailsOffcanvas", viewModel);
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
