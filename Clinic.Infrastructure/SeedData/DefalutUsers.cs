namespace Templete.Infrastructure.SeedData
{
    public static class DefalutUsers
    {
        public static async Task SeedSuperAdminUserAsync(UserManager<User> userManager, string password)
        {
            if (!await userManager.Users.AnyAsync())
            {
                var suberAdmin = new User
                {
                    Name = "Admin",
                    UserName = "Admin",
                    Email = "Admin@Clinc.com",
                    CreateDate = DateTime.UtcNow,
                    LastAction = LastAction.Insert,
                };

                var user = await userManager.FindByNameAsync(suberAdmin.UserName);
                if (user is null)
                {
                    var result = await userManager.CreateAsync(suberAdmin, password);
                    if (result.Succeeded)
                        result = await userManager.AddToRoleAsync(suberAdmin, AppRoles.Admin);
                    if (!result.Succeeded)
                        throw new InvalidOperationException($"Could not seed the administrator: {string.Join(", ", result.Errors.Select(e => e.Code))}");
                }
            }
        }
    }
}
