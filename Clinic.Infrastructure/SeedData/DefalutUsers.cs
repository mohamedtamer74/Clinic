namespace Templete.Infrastructure.SeedData
{
    public static class DefalutUsers
    {
        public static async Task SeedSuperAdminUserAsync(UserManager<User> userManager, RoleManager<Role> roleManager)
        {
            if (!userManager.Users.Any())
            {
                var suberAdmin = new User
                {
                    Name = "Admin",
                    UserName = "Admin",
                    Email = "Admin@Clinc.com",
                    CreateDate = DateTime.Now,
                    LastAction = LastAction.Insert,
                };

                var user = await userManager.FindByNameAsync(suberAdmin.UserName);
                if (user is null)
                {
                    await userManager.CreateAsync(suberAdmin, "12345678");
                    await userManager.AddToRoleAsync(suberAdmin, AppRoles.Admin);
                }
            }
        }
    }
}
