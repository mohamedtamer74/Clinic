namespace Clinic.Application.ExtensionMethods;

public static class UserUpdateExtensions
{
    public static async Task<int> UpdateStatusAsync(this IQueryable<User> users, int userId, int currentUserId)
    {
        return await users.Where(user => user.Id == userId)
            .Where(a => a.LastAction != LastAction.Delete)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(user => user.ModifiedUserId, currentUserId)
                .SetProperty(user => user.ModifiedDate, DateTime.UtcNow));
    }

    public static async Task<int> SoftDeleteAsync(this IQueryable<User> users, int userId, int currentUserId)
    {
        return await users.Where(user => user.Id == userId)
            .Where(a => a.LastAction != LastAction.Delete)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(user => user.LastAction, LastAction.Delete)
                .SetProperty(user => user.ModifiedUserId, currentUserId)
                .SetProperty(user => user.ModifiedDate, DateTime.UtcNow));
    }

    public static async Task<int> RestoreAsync(this IQueryable<User> users, int userId, int currentUserId)
    {
        return await users.Where(user => user.Id == userId)
            .Where(a => a.LastAction == LastAction.Delete)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(user => user.LastAction, LastAction.Update)
                .SetProperty(user => user.ModifiedUserId, currentUserId)
                .SetProperty(user => user.ModifiedDate, DateTime.UtcNow));
    }
}


