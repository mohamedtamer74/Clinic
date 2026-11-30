namespace Clinic.Web.Controllers;

[AllowAnonymous]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class AuthenticationController : Controller
{
    private readonly SignInManager<User> _signInManager;
    private readonly UserManager<User> _userManager;
    private readonly IStringLocalizer<AuthenticationController> _localization;
    public AuthenticationController(SignInManager<User> signInManager, IStringLocalizer<AuthenticationController> localization, UserManager<User> userManager)
    {
        _signInManager = signInManager;
        _localization = localization;
        _userManager = userManager;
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
        returnUrl ??= Url.Content("~/");

        if (!ModelState.IsValid)
        {
            return View(model);
        }
        var user = await _userManager.Users
         .FirstOrDefaultAsync(u => (u.NormalizedUserName == model.Username || u.NormalizedEmail == model.Username));
        if (user is null)
        {
            TempData["ErrorMessage"] = "المستخدم غير موجود";
            return View(nameof(SignIn));
        }
        if (user.LastAction == LastAction.Delete)
        {
            TempData["ErrorMessage"] = "المستخدم غير موجود";
            return View(nameof(SignIn));
        }

        var result = await _signInManager.PasswordSignInAsync(model.Username, model.Password, true, true);

        if (result.Succeeded)
        {
            return LocalRedirect(returnUrl);
        }

        if (result.IsLockedOut)
        {
            return View("Lockout");
        }

        TempData["ErrorMessage"] = _localization["invalidLogin"];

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
