using Clinic.Application.ExtensionMethods;
using Clinic.Infrastructure.Filters;
using Clinic.Web.Middlewares;

namespace Clinic.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class UsersController : Controller
{
    private readonly UserManager<User> _userManager;
    private readonly RoleManager<Role> _roleManager;
    protected IUnitOfWork _unitOfWork;
    public readonly IStringLocalizer _localization;
    private readonly IBaseRepository<Doctor> _doctorRepository;
    private readonly ClinicPortalScope _portal;
    private readonly ApplicationDbContext _db;
    private readonly IClinicSubscriptionAccess _subscription;

    public UsersController(UserManager<User> userManager, IStringLocalizer<AuthenticationController> localization,
        RoleManager<Role> roleManager, IUnitOfWork unitOfWork, IBaseRepository<Doctor> doctorRepository,
        ClinicPortalScope portal, ApplicationDbContext db, IClinicSubscriptionAccess subscription)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _unitOfWork = unitOfWork;
        _localization = localization;
        _doctorRepository = doctorRepository;
        _portal = portal;
        _db = db;
        _subscription = subscription;
    }

    public async Task<IActionResult> Index()
    {
        var userEntities = await ManagedUsers(includeSoftDeleted: true).AsNoTracking()
            .Select(u => new
            {
                u.Id,
                u.Name,
                u.UserName,
                u.PhoneNumber,
                u.LastAction,
            })
            .ToListAsync(HttpContext.RequestAborted);

        var users = new List<UserViewModel>();

        foreach (var u in userEntities)
        {
            var user = new User { Id = u.Id };
            var roles = _portal.Enabled ? new[] { AppRoles.Assistant } : await _userManager.GetRolesAsync(user);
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
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var roles = await AssignableRoles().ToListAsync(cancellationToken);
        return PartialView("_Form", new UserFormViewModel
        {
            Roles = RoleOptions(roles),
            SelectedRole = _portal.Enabled ? roles.SingleOrDefault()?.Id ?? 0 : 0
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create(UserFormViewModel viewModel)
    {
        if (!await CanManageStaffAsync())
            return Forbid();

        if (string.IsNullOrWhiteSpace(viewModel.Password))
            ModelState.AddModelError(nameof(viewModel.Password), _localization[Errors.RequiredField].Value);

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var cancellationToken = HttpContext.RequestAborted;
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var role = await ValidateUserFormAsync(viewModel, existingUser: null, cancellationToken);
        if (!ModelState.IsValid || role is null)
            return ValidationProblem(ModelState);

        var user = new User
        {
            Name = viewModel.Name,
            UserName = viewModel.UserName,
            PhoneNumber = viewModel.PhoneNumber,
            Email = viewModel.Email
        };
        user.SetCreatedOn(User.GetUserId());
        var result = await _userManager.CreateAsync(user, viewModel.Password!);
        if (!result.Succeeded)
            return IdentityValidationProblem(result);

        var roleResult = await _userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
            return RoleAssignmentProblem();

        await transaction.CommitAsync(cancellationToken);
        return PartialView("_Row", UserRow(user, [role]));
    }

    [HttpGet, ValidateAjaxOnly]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var user = await ManagedUsers().AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        if (user is null)
            return NotFound();

        var currentRoles = await _userManager.GetRolesAsync(user);
        var roles = await AssignableRoles().ToListAsync(cancellationToken);
        return PartialView("_Form", new UserFormViewModel
        {
            UserId = user.Id,
            Name = user.Name,
            UserName = user.UserName!,
            PhoneNumber = user.PhoneNumber,
            SelectedRole = roles.FirstOrDefault(role => currentRoles.Contains(role.Name!))?.Id ?? 0,
            Roles = RoleOptions(roles)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(UserFormViewModel viewModel)
    {
        if (!await CanManageStaffAsync())
            return Forbid();

        var changingPassword = !string.IsNullOrWhiteSpace(viewModel.Password);
        if (changingPassword && string.IsNullOrEmpty(viewModel.CurrentPassword))
            ModelState.AddModelError(nameof(viewModel.CurrentPassword), _localization["CurrentPasswordRequired"].Value);

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var cancellationToken = HttpContext.RequestAborted;
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var user = await ManagedUsers().FirstOrDefaultAsync(candidate => candidate.Id == viewModel.UserId, cancellationToken);
        if (user is null)
            return NotFound();

        var role = await ValidateUserFormAsync(viewModel, user, cancellationToken);
        if (!ModelState.IsValid || role is null)
            return ValidationProblem(ModelState);

        user.Name = viewModel.Name;
        user.UserName = viewModel.UserName;
        user.PhoneNumber = viewModel.PhoneNumber;
        user.SetLastUpdatedOn(User.GetUserId());

        var result = changingPassword
            ? await _userManager.ChangePasswordAsync(user, viewModel.CurrentPassword!, viewModel.Password!)
            : await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return IdentityValidationProblem(result);

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (!currentRoles.Contains(role))
        {
            var added = await _userManager.AddToRoleAsync(user, role);
            if (!added.Succeeded)
                return RoleAssignmentProblem();
        }

        var obsoleteRoles = currentRoles.Where(currentRole => currentRole != role).ToArray();
        if (obsoleteRoles.Length > 0)
        {
            var removed = await _userManager.RemoveFromRolesAsync(user, obsoleteRoles);
            if (!removed.Succeeded)
                return RoleAssignmentProblem();
        }

        await transaction.CommitAsync(cancellationToken);
        return PartialView("_Row", UserRow(user, [role]));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await CanManageStaffAsync())
            return Forbid();

        var users = _portal.Enabled ? ManagedUsers(includeSoftDeleted: true) : _userManager.Users.IncludeSoftDeleted();
        var result = await users.SoftDeleteAsync(id, User.GetUserId() ?? 0);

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
        if (!await CanManageStaffAsync())
            return Forbid();

        var users = _portal.Enabled ? ManagedUsers(includeSoftDeleted: true) : _userManager.Users.IncludeSoftDeleted();
        var result = await users.RestoreAsync(id, User.GetUserId() ?? 0);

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

    private IQueryable<User> ManagedUsers(bool includeSoftDeleted = false)
    {
        var users = includeSoftDeleted ? _userManager.Users.IncludeSoftDeleted() : _userManager.Users;
        if (_portal.Enabled)
        {
            var assistant = _roleManager.NormalizeKey(AppRoles.Assistant);
            var memberships = from link in _db.UserRoles
                              join role in _db.Roles on link.RoleId equals role.Id
                              select new { link.UserId, role.NormalizedName };
            return users.Where(user =>
                memberships.Any(role => role.UserId == user.Id && role.NormalizedName == assistant) &&
                !memberships.Any(role => role.UserId == user.Id && role.NormalizedName != assistant));
        }

        var doctorUserIds = _doctorRepository.AsQueryable(includeSoftDeleted: true).Select(doctor => doctor.UserId);
        return users.Where(user => !doctorUserIds.Contains(user.Id));
    }

    private IQueryable<Role> AssignableRoles() => _roleManager.Roles.AsNoTracking()
        .Where(role => _portal.Enabled ? role.Name == AppRoles.Assistant :
            role.Name != null && role.Name != AppRoles.Doctor && role.Name != AppRoles.PlatformAdmin)
        .OrderBy(role => role.Name);

    private async Task<bool> CanManageStaffAsync() => !_portal.Enabled ||
        (await _subscription.GetStatusAsync(HttpContext.RequestAborted))?.State != ClinicSubscriptionState.Expired;

    private List<SelectListItem> RoleOptions(IEnumerable<Role> roles) => roles
        .Select(role => new SelectListItem(role.Name is null ? string.Empty : _localization[role.Name].Value, role.Id.ToString()))
        .ToList();

    private async Task<string?> ValidateUserFormAsync(UserFormViewModel viewModel, User? existingUser, CancellationToken cancellationToken)
    {
        if (Regex.IsMatch(viewModel.UserName, @"p{IsArabic}"))
            ModelState.AddModelError(nameof(viewModel.UserName), _localization["ArabicUserNameNotAllowed"].Value);
        else if (viewModel.UserName != existingUser?.UserName &&
            await UserNameIsTakenAsync(viewModel.UserName, existingUser?.Id ?? 0, cancellationToken))
            ModelState.AddModelError(nameof(viewModel.UserName), _localization["DuplicateUserName"].Value);

        if (viewModel.PhoneNumber != existingUser?.PhoneNumber &&
            await PhoneIsTakenAsync(viewModel.PhoneNumber, existingUser?.Id ?? 0, cancellationToken))
            ModelState.AddModelError(nameof(viewModel.PhoneNumber), _localization["DuplicateUserPhone"].Value);

        var role = await AssignableRoles().Where(role => role.Id == viewModel.SelectedRole)
            .Select(role => role.Name).FirstOrDefaultAsync(cancellationToken);
        if (role is null)
            ModelState.AddModelError(nameof(viewModel.SelectedRole), _localization["InvalidUserRole"].Value);

        return role;
    }

    private IActionResult IdentityValidationProblem(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            var field = error.Code switch
            {
                nameof(IdentityErrorDescriber.InvalidUserName) or nameof(IdentityErrorDescriber.DuplicateUserName) => nameof(UserFormViewModel.UserName),
                nameof(IdentityErrorDescriber.PasswordMismatch) => nameof(UserFormViewModel.CurrentPassword),
                _ when error.Code.StartsWith("Password", StringComparison.Ordinal) => nameof(UserFormViewModel.Password),
                _ => string.Empty
            };
            var message = error.Code switch
            {
                nameof(IdentityErrorDescriber.PasswordTooShort) => _localization[error.Code, _userManager.Options.Password.RequiredLength].Value,
                nameof(IdentityErrorDescriber.PasswordRequiresUniqueChars) => _localization[error.Code, _userManager.Options.Password.RequiredUniqueChars].Value,
                _ => _localization[error.Code].Value
            };
            ModelState.AddModelError(field, string.IsNullOrWhiteSpace(message) ? error.Description : message);
        }

        return ValidationProblem(ModelState);
    }

    private IActionResult RoleAssignmentProblem()
    {
        ModelState.AddModelError(nameof(UserFormViewModel.SelectedRole), _localization["UserRoleAssignmentFailed"].Value);
        return ValidationProblem(ModelState);
    }

    private async Task<UserViewModel?> BuildUserViewModelAsync(int userId)
    {
        var user = await _userManager.Users.AsNoTracking().IncludeSoftDeleted()
            .FirstOrDefaultAsync(value => value.Id == userId, HttpContext.RequestAborted);
        return user is null ? null : UserRow(user, await _userManager.GetRolesAsync(user));
    }

    private UserViewModel UserRow(User user, IEnumerable<string> roles) => new()
    {
        Id = user.Id,
        Name = user.Name,
        UserName = user.UserName!,
        PhoneNumber = user.PhoneNumber ?? string.Empty,
        LastAction = user.LastAction,
        Roles = roles.Select(role => _localization[role].Value).ToList()
    };

    public async Task<IActionResult> AllowPhoneNumber(string phoneNumber, int userId, CancellationToken cancellationToken)
    {
        var isTaken = await PhoneIsTakenAsync(phoneNumber, userId, cancellationToken);
        if (isTaken && userId > 0)
            return Json(await _userManager.Users.AnyAsync(user => user.Id == userId && user.PhoneNumber == phoneNumber, cancellationToken));

        return Json(!isTaken);
    }

    public async Task<IActionResult> AllowUserName(string userName, int userId, CancellationToken cancellationToken) =>
        Json(!await UserNameIsTakenAsync(userName, userId, cancellationToken));

    private Task<bool> PhoneIsTakenAsync(string? phoneNumber, int userId, CancellationToken cancellationToken) =>
        _userManager.Users.AnyAsync(user => user.Id != userId && user.PhoneNumber == phoneNumber, cancellationToken);

    private Task<bool> UserNameIsTakenAsync(string userName, int userId, CancellationToken cancellationToken)
    {
        var normalizedName = _userManager.NormalizeName(userName);
        return _userManager.Users.IncludeSoftDeleted()
            .AnyAsync(user => user.Id != userId && user.NormalizedUserName == normalizedName, cancellationToken);
    }
}
