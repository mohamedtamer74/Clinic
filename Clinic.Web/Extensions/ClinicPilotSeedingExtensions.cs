using Clinic.Web.Middlewares;
using Templete.Infrastructure.SeedData;

namespace Clinic.Web.Extensions;

public static class ClinicPilotSeedingExtensions
{
    public static async Task SeedClinicPilotAsync(this WebApplication app)
    {
        var firstPassword = app.Configuration["Tenancy:DevelopmentSeed:AlShifaPassword"];
        var secondPassword = app.Configuration["Tenancy:DevelopmentSeed:AlNoorPassword"];
        var platformPassword = app.Configuration["Tenancy:DevelopmentSeed:PlatformPassword"];
        if (string.IsNullOrWhiteSpace(firstPassword) && string.IsNullOrWhiteSpace(secondPassword) && string.IsNullOrWhiteSpace(platformPassword))
            return;

        await EnsureOnboardingRolesAsync(app.Services);
        await SeedAccountAsync(app.Services, firstPassword, "al-shifa", "عيادة الشفاء");
        await SeedAccountAsync(app.Services, secondPassword, "al-noor", "عيادة النور");
        await SeedAccountAsync(app.Services, platformPassword);
    }

    public static async Task BootstrapPlatformAdminAsync(this WebApplication app)
    {
        var username = app.Configuration["Tenancy:PlatformAdmin:Username"];
        var password = app.Configuration["Tenancy:PlatformAdmin:Password"];
        if (string.IsNullOrWhiteSpace(username) && string.IsNullOrWhiteSpace(password))
            return;
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Platform administrator bootstrap requires a username and password.");

        await EnsureOnboardingRolesAsync(app.Services);
        await SeedAccountAsync(app.Services, password, platformUsername: username.Trim());
    }

    private static async Task EnsureOnboardingRolesAsync(IServiceProvider services)
    {
        await using var serviceScope = services.CreateAsyncScope();
        var roles = serviceScope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
        foreach (var name in new[] { AppRoles.Admin, AppRoles.PlatformAdmin })
        {
            if (await roles.RoleExistsAsync(name))
                continue;

            var result = await roles.CreateAsync(new Role { Name = name, LastAction = LastActionName.Insert });
            if (!result.Succeeded && !await roles.RoleExistsAsync(name))
                EnsureSucceeded(result);
        }
    }

    private static async Task SeedAccountAsync(IServiceProvider services, string? password, string? slug = null,
        string? clinicName = null, string platformUsername = "PlatformAdmin")
    {
        if (string.IsNullOrWhiteSpace(password))
            return;

        await using var serviceScope = services.CreateAsyncScope();
        var portal = serviceScope.ServiceProvider.GetRequiredService<ClinicPortalScope>();
        var db = serviceScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var users = serviceScope.ServiceProvider.GetRequiredService<UserManager<User>>();
        await using var transaction = await db.Database.BeginTransactionAsync();

        if (slug is null)
        {
            portal.SelectPlatform();
        }
        else
        {
            var clinic = await db.ClinicTenants.SingleOrDefaultAsync(c => c.Slug == slug);
            if (clinic is null)
            {
                clinic = new ClinicTenant { Slug = slug, Name = clinicName! };
                db.ClinicTenants.Add(clinic);
                await db.SaveChangesAsync();
            }
            else if (await db.ClinicOwnerInvitations.AnyAsync(invitation => invitation.ClinicId == clinic.Id))
            {
                return;
            }
            portal.SelectClinic(clinic);
        }

        var username = portal.IsPlatform ? platformUsername : "Admin";
        if (await users.FindByNameAsync(username) is null)
        {
            var user = new User { Name = username, UserName = username, ClinicId = portal.ClinicId };
            EnsureSucceeded(await users.CreateAsync(user, password));
            EnsureSucceeded(await users.AddToRoleAsync(user, portal.IsPlatform ? AppRoles.PlatformAdmin : AppRoles.Admin));
        }

        await transaction.CommitAsync();
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not seed the clinic pilot: {string.Join(", ", result.Errors.Select(e => e.Code))}");
    }
}
