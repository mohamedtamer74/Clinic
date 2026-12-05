
using Templete.Infrastructure.SeedData;
using Clinic.Web.Middlewares;
using Microsoft.AspNetCore.Authentication;

namespace Clinic.Web.Extensions
{
    public static class IdentityContext
    {
        public static void AddLocalIdentity(this IServiceCollection Services, ConfigurationManager configuration)
        {
            Services.AddIdentity<User, Role>(options =>
            {
                options.Password.RequiredLength = 12;
                options.Password.RequiredUniqueChars = 4;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequireDigit = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.User.RequireUniqueEmail = false;
            })
                           .AddEntityFrameworkStores<ApplicationDbContext>()
                           .AddClaimsPrincipalFactory<ClinicClaimsPrincipalFactory>()
                           .AddDefaultTokenProviders();

            Services.ConfigureApplicationCookie(options =>
            {
                if (configuration.GetValue<bool>("Tenancy:Enabled"))
                    options.Cookie.Name = ".Clinic.TenantSession";

                options.LoginPath = "/Authentication/SignIn";
                options.LogoutPath = "/Authentication/Logout";
                options.AccessDeniedPath = "/Authentication/AccessDenied";
                options.ExpireTimeSpan = TimeSpan.FromDays(2);

                var validateStamp = options.Events.OnValidatePrincipal;
                var redirectToLogin = options.Events.OnRedirectToLogin;
                var redirectToAccessDenied = options.Events.OnRedirectToAccessDenied;
                options.Events.OnValidatePrincipal = context =>
                {
                    var scope = context.HttpContext.RequestServices.GetRequiredService<ClinicPortalScope>();
                    var claim = context.Principal?.FindFirst(ClinicPortalScope.ClinicClaim)?.Value;
                    if (scope.ClinicId == 0 || ((scope.Enabled || claim is not null) && claim != scope.ClaimValue))
                    {
                        context.RejectPrincipal();
                        return Task.CompletedTask;
                    }

                    return validateStamp(context);
                };
                options.Events.OnRedirectToLogin = context =>
                {
                    var scope = context.HttpContext.RequestServices.GetRequiredService<ClinicPortalScope>();
                    if (scope.Enabled)
                    {
                        var request = context.Request;
                        context.RedirectUri = scope.LoginPath + QueryString.Create(options.ReturnUrlParameter,
                            request.PathBase + request.Path + request.QueryString);
                    }

                    return redirectToLogin(context);
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    var scope = context.HttpContext.RequestServices.GetRequiredService<ClinicPortalScope>();
                    if (!scope.Enabled)
                        return redirectToAccessDenied(context);

                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });

        }

        public static async Task DefaultDataSeedingAsync(this WebApplication app)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

            await DefalutRoles.SeedRoles(roleManager);
            var adminPassword = app.Configuration["DevelopmentSeed:AdminPassword"];
            var doctorPassword = app.Configuration["DevelopmentSeed:DoctorPassword"];

            await using var transaction = await context.Database.BeginTransactionAsync();
            if (!string.IsNullOrWhiteSpace(adminPassword))
                await DefalutUsers.SeedSuperAdminUserAsync(userManager, adminPassword);
            if (!string.IsNullOrWhiteSpace(doctorPassword))
                await DemoDataSeeder.SeedAsync(context, userManager, doctorPassword);
            await transaction.CommitAsync();

        }
    }
}
