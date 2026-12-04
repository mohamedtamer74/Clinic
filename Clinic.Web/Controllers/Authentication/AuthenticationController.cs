namespace Clinic.Web.Controllers;

[AllowAnonymous]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class AuthenticationController : Controller
{
    private static readonly User UnknownUser = new();
    private static readonly string UnknownUserHash = new PasswordHasher<User>().HashPassword(UnknownUser, Guid.NewGuid().ToString());
    private readonly SignInManager<User> _signInManager;
    private readonly UserManager<User> _userManager;
    private readonly IStringLocalizer<AuthenticationController> _localization;
    private readonly IClinicBookingConfiguration _bookingConfiguration;
    public AuthenticationController(SignInManager<User> signInManager, IStringLocalizer<AuthenticationController> localization,
        UserManager<User> userManager, IClinicBookingConfiguration bookingConfiguration)
    {
        _signInManager = signInManager;
        _localization = localization;
        _userManager = userManager;
        _bookingConfiguration = bookingConfiguration;
    }
    [HttpGet]
    public IActionResult SignIn(string returnUrl = null!)
    {
        returnUrl ??= Url.Content("~/");

        ViewData["ReturnUrl"] = returnUrl;

        return View();
    }

    [HttpPost]
    public async Task<IActionResult> SignIn(LoginViewModel model, string returnUrl = null!)
    {
        returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/");
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }
        var username = _userManager.NormalizeName(model.Username);
        var email = _userManager.NormalizeEmail(model.Username);
        var matches = await _userManager.Users
            .Where(u => u.NormalizedUserName == username || u.NormalizedEmail == email)
            .OrderByDescending(u => u.NormalizedUserName == username)
            .Take(2).ToListAsync(HttpContext.RequestAborted);
        var user = matches.FirstOrDefault(u => u.NormalizedUserName == username);
        if (user is null && matches.Count == 1)
            user = matches[0];

        if (user is not null && _userManager.SupportsUserLockout && !await _userManager.IsLockedOutAsync(user))
        {
            var result = await _signInManager.PasswordSignInAsync(user, model.Password, isPersistent: true, lockoutOnFailure: true);
            if (result.Succeeded)
            {
                if (await _userManager.IsInRoleAsync(user, AppRoles.Admin) &&
                    await _bookingConfiguration.GetModeAsync(HttpContext.RequestAborted) is null)
                {
                    return RedirectToAction(nameof(ClinicSetupController.Index), "ClinicSetup");
                }

                return LocalRedirect(returnUrl);
            }
        }
        else
        {
            _userManager.PasswordHasher.VerifyHashedPassword(UnknownUser, UnknownUserHash, model.Password);
        }

        ModelState.AddModelError(string.Empty, _localization["invalidLogin"]);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(SignIn));
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
