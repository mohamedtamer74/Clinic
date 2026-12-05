
using Clinic.Application.Services;
using Clinic.Application.ViewModels;
using Clinic.Domain.Entities;
using Clinic.Web.Middlewares;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Web.Controllers.Common;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly IDoctorService _doctorService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ClinicPortalScope _portal;
    private readonly IClinicSubscriptionAccess _subscription;

    public DashboardController(
        IDashboardService dashboardService,
        IDoctorService doctorService,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork,
        ClinicPortalScope portal,
        IClinicSubscriptionAccess subscription)
    {
        _dashboardService = dashboardService;
        _doctorService = doctorService;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _portal = portal;
        _subscription = subscription;
    }

    [HttpGet]
    public async Task<ActionResult<DashboardViewModel>> GetDashboardData(
        [FromQuery] int? doctorId = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        if (!await CanReadDashboardAsync(cancellationToken))
            return Forbid();

        int? resolvedDoctorId = doctorId;
        if (!resolvedDoctorId.HasValue && _currentUserService.UserId.HasValue)
        {
            resolvedDoctorId = await _doctorService.GetDoctorIdByUserIdAsync(_currentUserService.UserId.Value, cancellationToken: HttpContext.RequestAborted);
        }

        var data = await _dashboardService.GetDashboardDataAsync(resolvedDoctorId, startDate, endDate, cancellationToken);
        data.DoctorId = resolvedDoctorId; // Set the DoctorId in the model
        return Ok(data);
    }

    [HttpGet("doctors")]
    public async Task<ActionResult<List<DoctorViewModel>>> GetDoctors()
    {
        if (!await CanReadDashboardAsync(HttpContext.RequestAborted))
            return Forbid();

        var doctors = await _unitOfWork.Repository<Doctor>()
            .AsQueryable().AsNoTracking()
            .Select(d => new DoctorViewModel
            {
                Id = d.Id,
                Name = d.User.Name
            })
            .ToListAsync(HttpContext.RequestAborted);
        return Ok(doctors);
    }

    private async Task<bool> CanReadDashboardAsync(CancellationToken cancellationToken) =>
        !_portal.Enabled ||
        (User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Assistant)) &&
        await _subscription.GetAsync(ClinicPlanModule.Appointments, cancellationToken) != ClinicModuleAccess.None;
}
