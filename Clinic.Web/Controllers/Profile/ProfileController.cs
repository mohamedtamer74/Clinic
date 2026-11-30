namespace Clinic.Web.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;

    public ProfileController(UserManager<User> userManager, SignInManager<User> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    public async Task<IActionResult> Me()
    {
        var userId = User.GetUserId();
        var user = await _userManager.FindByIdAsync(userId.ToString()!);
        if (user == null)
            return NotFound();

        var roles = await _userManager.GetRolesAsync(user);

        var viewModel = new UserViewModel
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email ?? string.Empty,
            UserName = user.UserName ?? string.Empty,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            LastAction = user.LastAction,
            Roles = roles
        };

        ViewBag.CreateDate = user.CreateDate;
        ViewBag.ModifiedDate = user.ModifiedDate;

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> EditProfile()
    {
        var userId = User.GetUserId();
        var user = await _userManager.FindByIdAsync(userId.ToString()!);
        if (user == null)
            return NotFound();

        var viewModel = new UserFormEditViewModel
        {
            Id = user.Id,
            Name = user.Name,
            UserName = user.UserName!,
            PhoneNumber = user.PhoneNumber
        };

        return View("EditProfileForm", viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> EditProfile(UserFormEditViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return BadRequest(GetModelStateErrors());

        if (viewModel.Id != User.GetUserId())
            return BadRequest("غير مسموح بتعديل بيانات مستخدم آخر");

        var user = await _userManager.FindByIdAsync(viewModel.Id.ToString());
        if (user == null)
            return NotFound();

        if (Regex.IsMatch(viewModel.UserName, @"\p{IsArabic}"))
            return BadRequest("❌ لا يُسمح باستخدام الأحرف العربية في اسم المستخدم");

        if (user.UserName != viewModel.UserName)
        {
            var isExist = _userManager.Users.Any(x => x.UserName == viewModel.UserName);
            if (isExist)
                return BadRequest("اسم المستخدم مستخدم بالفعل");
        }

        user.Name = viewModel.Name;
        user.UserName = viewModel.UserName;
        user.PhoneNumber = viewModel.PhoneNumber;
        user.SetLastUpdatedOn(User.GetUserId());

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
            return BadRequest(string.Join(", ", updateResult.Errors.Select(e => e.Description)));

        if (!string.IsNullOrWhiteSpace(viewModel.Password))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var resetResult = await _userManager.ResetPasswordAsync(user, token, viewModel.Password);
            if (!resetResult.Succeeded)
                return BadRequest(string.Join(", ", resetResult.Errors.Select(e => e.Description)));
        }

        await _signInManager.RefreshSignInAsync(user);

        return RedirectToAction(nameof(Me));
    }

    private string GetModelStateErrors()
    {
        return string.Join(" | ", ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage));
    }
}
