using Clinic.Application.ExtensionMethods;
using Clinic.Infrastructure.Filters;

namespace Clinic.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class UsersController : Controller
{
    private readonly UserManager<User> _userManager;
    private readonly RoleManager<Role> _roleManager;
    protected IUnitOfWork _unitOfWork;
    public readonly IStringLocalizer _localization;
    private readonly IBaseRepository<Doctor> _doctorRepository;
    private readonly IBaseRepository<DoctorSchedule> _doctorScheduleRepository;

    public UsersController(UserManager<User> userManager, IStringLocalizer<AuthenticationController> localization, RoleManager<Role> roleManager, IUnitOfWork unitOfWork, IBaseRepository<Doctor> doctorRepository, IBaseRepository<DoctorSchedule> doctorScheduleRepository)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _unitOfWork = unitOfWork;
        _localization = localization;
        _doctorRepository = doctorRepository;
        _doctorScheduleRepository = doctorScheduleRepository;
    }

    public async Task<IActionResult> Index()
    {
        // جيب الـ IDs للدكاتره عشان نستثنيهم (بما فيهم المحذوفين)
        var doctorUserIds = await _doctorRepository.AsQueryable(includeSoftDeleted: true)
            .Select(d => d.UserId)
            .ToListAsync();

        var userEntities = await _userManager.Users.IgnoreQueryFilters()
            .Where(u => !doctorUserIds.Contains(u.Id))
            .Select(u => new
            {
                u.Id,
                u.Name,
                u.UserName,
                u.PhoneNumber,
                u.LastAction,
            })
            .ToListAsync();

        var users = new List<UserViewModel>();

        foreach (var u in userEntities)
        {
            var user = new User { Id = u.Id };
            var roles = await _userManager.GetRolesAsync(user);
            users.Add(new UserViewModel
            {
                Id = u.Id,
                Name = u.Name,
                UserName = u.UserName,
                PhoneNumber = u.PhoneNumber,
                LastAction = u.LastAction,
                Roles = roles.Select(role => _localization[role].Value).ToList()
            });
        }

        return View(users);
    }

    [HttpGet]
    public IActionResult Create()
    {
        var userFormViewModel = new UserFormViewModel
        {
            Roles = _roleManager.Roles
                .Where(role => role.Name != AppRoles.Doctor) //  استثناء دور الطبيب 
                .Select(role => new SelectListItem
                {
                    Value = role.Id.ToString(),
                    Text = _localization[role.Name]
                }).ToList()
        };
        return PartialView("_Form", userFormViewModel);
    }
    [HttpPost]
    public async Task<IActionResult> Create(UserFormViewModel viewModel)
    {
        var isExist = _userManager.Users.Any(x => x.UserName == viewModel.UserName);
        if (isExist)
        {
            return BadRequest("المستخدم موجود بالفعل");
        }
        var hasArabic = System.Text.RegularExpressions.Regex.IsMatch(viewModel.UserName, @"\p{IsArabic}");
        if (hasArabic)
        {
            return BadRequest("❌ لا يُسمح باستخدام الأحرف العربية في اسم المستخدم");
        }

        var model = viewModel.Adapt<User>();
        model.SetCreatedOn(User.GetUserId());
        var result = await _userManager.CreateAsync(model, viewModel.Password);

        if (result.Succeeded)
        {
            var user = await _userManager.Users.FirstOrDefaultAsync(x => x.UserName == viewModel.UserName);

            var roles = await _roleManager.Roles
             .FirstOrDefaultAsync(r => r.Id == viewModel.SelectedRole);

            if (roles != null)
                await _userManager.AddToRoleAsync(user!, roles.Name!);

            if (user != null)
            {
                var view = await BuildUserViewModelAsync(user.Id);
                if (view != null)
                    return PartialView("_Row", view);
            }
        }

        return View(viewModel);
    }

    [HttpGet, ValidateAjaxOnly]
    public virtual async Task<IActionResult> Edit(int id)
    {
        var user = await _userManager.Users.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, HttpContext.RequestAborted);
        if (user == null)
            return NotFound();

        var roleName = await _userManager.GetRolesAsync(user);

        var selectedRole = await _roleManager.Roles.AsNoTracking()
            .Where(r => roleName.Contains(r.Name!))
            .Select(r => r.Id)
            .FirstOrDefaultAsync(HttpContext.RequestAborted);
        var roles = await _roleManager.Roles.AsNoTracking().ToListAsync(HttpContext.RequestAborted);

        var viewModel = new UserFormViewModel
        {
            UserId = user.Id,
            Name = user.Name,
            UserName = user.UserName,
            PhoneNumber = user.PhoneNumber,
            SelectedRole = selectedRole,
            Roles = roles
                .Select(role => new SelectListItem
                {
                    Value = role.Id.ToString(),
                    Text = _localization[role.Name]
                }).ToList()
        };

        if (viewModel == null)
            return NotFound();

        return PartialView("_Form", viewModel);
    }
    [HttpPost, ValidateModelState]
    public virtual async Task<IActionResult> Edit(UserFormViewModel formView)
    {
        var user = await _userManager.Users.FirstOrDefaultAsync(x => x.Id == formView.UserId);
        if (user == null)
            return NotFound();
        var hasArabic = System.Text.RegularExpressions.Regex.IsMatch(formView.UserName, @"\p{IsArabic}");
        if (hasArabic)
        {
            return BadRequest("❌ لا يُسمح باستخدام الأحرف العربية في اسم المستخدم");
        }
        if (user.UserName != formView.UserName)
        {
            var isExist = _userManager.Users.Any(x => x.UserName == formView.UserName);
            if (isExist)
            {
                return BadRequest("المستخدم موجود بالفعل");
            }
        }
        formView.Adapt(user);
        user.SetLastUpdatedOn(User.GetUserId());
        await _userManager.UpdateAsync(user);

        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);

        var newRoles = await _roleManager.Roles
            .Where(r => r.Id == formView.SelectedRole)
            .Select(r => r.Name!)
            .ToListAsync();

        await _userManager.AddToRolesAsync(user, newRoles);

        var view = await BuildUserViewModelAsync(user.Id);
        if (view == null)
            return NotFound();

        return PartialView("_Row", view);
    }
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _userManager.Users.AsQueryable().IgnoreQueryFilters().SoftDeleteAsync(id, User.GetUserId() ?? 0);

        if (result <= 0)
            return BadRequest();

        var view = await BuildUserViewModelAsync(id);
        if (view == null)
            return NotFound();

        return PartialView("_Row", view);
    }

    [HttpPost]
    public async Task<IActionResult> Restore(int id)
    {
        var result = await _userManager.Users.AsQueryable().IgnoreQueryFilters().RestoreAsync(id, User.GetUserId() ?? 0);

        if (result <= 0)
            return BadRequest();

        var view = await BuildUserViewModelAsync(id);
        if (view == null)
            return NotFound();

        return PartialView("_Row", view);
    }
    [HttpPost]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var result = await _userManager.Users.AsQueryable()
            .UpdateStatusAsync(id, User.GetUserId() ?? 0);

        if (result <= 0)
            return BadRequest();

        return Ok();
    }

    private async Task<UserViewModel?> BuildUserViewModelAsync(int userId)
    {
        var user = await _userManager.Users.AsNoTracking().IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == userId);
        if (user == null)
            return null;

        var userForRoles = new User { Id = user.Id };
        var userRoles = await _userManager.GetRolesAsync(userForRoles);

        return new UserViewModel
        {
            Id = user.Id,
            Name = user.Name,
            UserName = user.UserName!,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            LastAction = user.LastAction,
            Roles = userRoles.Select(role => _localization[role].Value).ToList()
        };
    }

    public IActionResult AllowPhoneNumber(string phoneNumber, int userId)
    {
        var user = _userManager.Users.FirstOrDefault(u => u.PhoneNumber == phoneNumber);
        var isAllowed = user is null || user.Id.Equals(userId);

        return Json(isAllowed);
    }

    public IActionResult AllowUserName(string userName, int userId)
    {
        var user = _userManager.Users.FirstOrDefault(u => u.UserName == userName);
        var isAllowed = user is null || user.Id.Equals(userId);
        return Json(isAllowed);
    }
}
