
using Clinic.Domain.Consts;
using Microsoft.EntityFrameworkCore.Query;
using System.Linq.Expressions;

namespace Clinic.Domain.Interfaces
{
    public interface IBaseRepository<T> where T : class
    {
        IEnumerable<T> GetAllAsync(Expression<Func<T, bool>> predicate, Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
                   Expression<Func<T, object>>? orderBy = null, string? orderByDirection = OrderBy.Descending, bool includeSoftDeleted = false);

        Task<T?> GetAsync(Expression<Func<T, bool>> predicate,
              Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null, bool includeSoftDeleted = false);

        Task AddAsync(T entity);

        Task AddAsync(List<T> entity);

        void Update(T entity);

        void UpdateRange(List<T> entity);

        void Delete(T entity);
        bool IsExists(Expression<Func<T, bool>> predicate, bool includeSoftDeleted = false);

        IQueryable<T> AsQueryable(bool includeSoftDeleted = false);

    }
}
