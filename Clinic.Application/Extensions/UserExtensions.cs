using System.Security.Claims;

namespace Clinic.Application.Extensions;

public static class UserExtensions
{
    public static int? GetUserId(this ClaimsPrincipal Claims)
    {
        return int.TryParse(Claims.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ? userId : null;
    }
    public static string? GetGivenName(this ClaimsPrincipal Claims)
    {
        var givenName = Claims.FindFirstValue(ClaimTypes.GivenName);
        return givenName;
    }
}
