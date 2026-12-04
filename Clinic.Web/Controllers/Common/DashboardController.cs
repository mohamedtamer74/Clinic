
using Clinic.Application.Services;
using Clinic.Application.ViewModels;
using Clinic.Domain.Entities;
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

    public DashboardController(
        IDashboardService dashboardService,
        IDoctorService doctorService,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _dashboardService = dashboardService;
        _doctorService = doctorService;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    public async Task<ActionResult<DashboardViewModel>> GetDashboardData(
        [FromQuery] int? doctorId = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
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
        var doctors = await _unitOfWork.Repository<Doctor>()
            .AsQueryable()
            .Include(d => d.User)
            .Select(d => new DoctorViewModel
            {
                Id = d.Id,
                Name = d.User.Name
            })
            .ToListAsync(HttpContext.RequestAborted);
        return Ok(doctors);
    }
}
