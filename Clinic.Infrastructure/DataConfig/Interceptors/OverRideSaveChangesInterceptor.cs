using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Clinic.Infrastructure.DataConfig.Interceptors;

public class OverRideSaveChangesInterceptor : SaveChangesInterceptor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public OverRideSaveChangesInterceptor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var dbContext = eventData.Context;
            var currentUser = _httpContextAccessor.HttpContext?.User.GetUserId();

            foreach (var entry in dbContext.ChangeTracker.Entries<EntityBase>())
            {

                if (entry.State == EntityState.Modified)
                {
                    entry.Entity.SetLastUpdatedOn(currentUser);
                }
                else if (entry.State == EntityState.Added)
                {
                    entry.Entity.SetCreatedOn(currentUser);
                }
                else if (entry.State == EntityState.Deleted)
                {
                    entry.State = EntityState.Modified;
                    entry.Entity.SetDeleted(currentUser);
                }
            }

            foreach (var entry in dbContext.ChangeTracker.Entries<User>())
            {
                if (entry.State == EntityState.Modified)
                {
                    // نجيب بس التغييرات الحقيقية (value comparison مش مجرد IsModified)
                    var realChangedProps = entry.Properties
                        .Where(p =>
                            p.IsModified &&
                            !Equals(p.OriginalValue, p.CurrentValue))
                        .Select(p => p.Metadata.Name)
                        .ToList();

                    // لو مفيش تغييرات حقيقية → تجاهل
                    if (!realChangedProps.Any())
                    {
                        entry.State = EntityState.Unchanged;
                        continue;
                    }

                    // نشيل تغييرات Identity الداخلية
                    var isOnlyIdentityChanges = realChangedProps.All(p =>
                        p == "SecurityStamp" ||
                        p == "ConcurrencyStamp");

                    if (isOnlyIdentityChanges)
                    {
                        entry.State = EntityState.Unchanged;
                        continue;
                    }

                    // تعديل حقيقي
                    entry.Entity.SetLastUpdatedOn(currentUser);
                }
                else if (entry.State == EntityState.Added)
                {
                    entry.Entity.SetCreatedOn(currentUser);
                }
                else if (entry.State == EntityState.Deleted)
                {
                    entry.State = EntityState.Modified;
                    entry.Entity.SetDeleted(currentUser);
                }
            }
            return await base.SavingChangesAsync(eventData, result, cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new DbUpdateException("Error in Saving Changes", new Exception("Error in Saving Changes"));
        }
    }
}

