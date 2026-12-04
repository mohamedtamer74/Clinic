using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;

namespace Clinic.Web.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IDashboardService _dashboardService;
        private readonly IDoctorService _doctorService;
        private readonly ICurrentUserService _currentUserService;

        public HomeController(
            ILogger<HomeController> logger,
            IDashboardService dashboardService,
            IDoctorService doctorService,
            ICurrentUserService currentUserService)
        {
            _logger = logger;
            _dashboardService = dashboardService;
            _doctorService = doctorService;
            _currentUserService = currentUserService;
        }

        public async Task<IActionResult> Index()
        {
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
