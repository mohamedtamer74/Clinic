namespace Clinic.Application.Extensions;

public static class SoftDeleteQueryExtensions
{
    public const string FilterName = "SoftDelete";

    public static IQueryable<TEntity> IncludeSoftDeleted<TEntity>(this IQueryable<TEntity> query)
        where TEntity : class => query.IgnoreQueryFilters([FilterName]);
}
