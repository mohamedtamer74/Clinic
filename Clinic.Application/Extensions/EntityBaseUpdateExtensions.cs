using Clinic.Domain.Bases;

namespace Clinic.Application.ExtensionMethods;

public static class EntityBaseUpdateExtensions
{
    public static async Task<int> RestoreAsync<T>(this IQueryable<T> entities, int id, int currentUserId)
        where T : EntityBase
    {
        return await entities.Where(e => e.Id == id)
            .Where(e => e.LastAction == LastAction.Delete)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(e => e.LastAction, LastAction.Update)
                .SetProperty(e => e.ModifiedUserId, currentUserId)
                .SetProperty(e => e.ModifiedDate, DateTime.UtcNow));
    }
}
