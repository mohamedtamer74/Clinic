using System.Diagnostics;
using Clinic.Web.Middlewares;
using Microsoft.AspNetCore.Authorization;

namespace Clinic.Web.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly IDashboardService _dashboardService;
        private readonly IDoctorService _doctorService;
        private readonly ICurrentUserService _currentUserService;
        private readonly ClinicPortalScope _portal;
        private readonly IClinicSubscriptionAccess _subscription;

        public HomeController(
            IDashboardService dashboardService,
            IDoctorService doctorService,
            ICurrentUserService currentUserService,
            ClinicPortalScope portal,
            IClinicSubscriptionAccess subscription)
        {
            _dashboardService = dashboardService;
            _doctorService = doctorService;
            _currentUserService = currentUserService;
            _portal = portal;
            _subscription = subscription;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var showBookings = !_portal.Enabled ||
                (User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Assistant)) &&
                await _subscription.GetAsync(ClinicPlanModule.Appointments, HttpContext.RequestAborted) != ClinicModuleAccess.None;
            ViewData["ShowBookings"] = showBookings;
            ViewData["ShowLegacyFinancials"] = !_portal.Enabled;
            if (!showBookings)
                return View(new DashboardViewModel());

            int? doctorId = null;
            if (_currentUserService.UserId.HasValue)
            {
                doctorId = await _doctorService.GetDoctorIdByUserIdAsync(_currentUserService.UserId.Value, cancellationToken: HttpContext.RequestAborted);
            }
            var model = await _dashboardService.GetDashboardDataAsync(doctorId, cancellationToken: HttpContext.RequestAborted);
            model.DoctorId = doctorId; // Set the DoctorId in the model
            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
