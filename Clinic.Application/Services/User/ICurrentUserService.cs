using System.Security.Claims;

namespace Clinic.Application.Services;

public interface ICurrentUserService
{
    int? UserId { get; }
    bool IsAdmin { get; }
}

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }
    public int? UserId => GetUserId();
    public bool IsAdmin => GetIsAdmin();
    private int? GetUserId()
    {
        var userIdClaim = _httpContextAccessor.HttpContext?.User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
        {
            return userId;
        }
        return null;
    }
    private bool GetIsAdmin()
    {
        var roleClaims = _httpContextAccessor.HttpContext?.User.Claims.Where(c => c.Type == ClaimTypes.Role);
        return roleClaims != null && roleClaims.Any(c => c.Value == AppRoles.Admin);
    }
}
