using System.Security.Claims;
using Clinic.Web.Middlewares;
using Microsoft.Extensions.Options;

namespace Clinic.Web.Extensions;

public sealed class ClinicClaimsPrincipalFactory(UserManager<User> users, RoleManager<Role> roles, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<User, Role>(users, roles, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(User user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        var scope = user.ClinicId?.ToString(System.Globalization.CultureInfo.InvariantCulture)
            ?? ClinicPortalScope.PlatformClaimValue;
        foreach (var claim in identity.FindAll(ClinicPortalScope.ClinicClaim).ToArray())
            identity.RemoveClaim(claim);
        identity.AddClaim(new Claim(ClinicPortalScope.ClinicClaim, scope));
        return identity;
    }
}
