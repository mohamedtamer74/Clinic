


namespace Templete.Infrastructure.SeedData
{
    public static class DefalutRoles
    {
        public static async Task SeedRoles(RoleManager<Role> roleManager)
        {
            if (!roleManager.Roles.Any())
            {
                await roleManager.CreateAsync(new Role() { Name = AppRoles.Admin, LastAction = LastAction.Insert.ToString() });
                await roleManager.CreateAsync(new Role() { Name = AppRoles.Doctor, LastAction = LastAction.Insert.ToString() });
                await roleManager.CreateAsync(new Role() { Name = AppRoles.Assistant, LastAction = LastAction.Insert.ToString() });
            }
        }
    }
}
