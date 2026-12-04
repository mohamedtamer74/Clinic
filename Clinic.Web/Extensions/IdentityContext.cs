
using Templete.Infrastructure.SeedData;

namespace Clinic.Web.Extensions
{
    public static class IdentityContext
    {
        public static void AddLocalIdentity(this IServiceCollection Services, ConfigurationManager configuration)
        {
            Services.AddIdentity<User, Role>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireDigit = false;
                options.User.RequireUniqueEmail = false;
            })
                           .AddEntityFrameworkStores<ApplicationDbContext>()
                           .AddDefaultTokenProviders();

            Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Authentication/SignIn";
                options.LogoutPath = "/Authentication/Logout";
                options.AccessDeniedPath = "/Authentication/AccessDenied";
                options.ExpireTimeSpan = TimeSpan.FromDays(2);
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
