using Clinic.Domain.Consts;
using Clinic.Domain.Interfaces;
using Clinic.Infrastructure.DataConfig;
using Microsoft.EntityFrameworkCore.Query;
using System.Linq.Expressions;

namespace Clinic.Infrastructure.Repositories
{
    public class BaseRepository<T> : IBaseRepository<T> where T : class
    {
        private readonly ApplicationDbContext _context;

        public BaseRepository(ApplicationDbContext templeteContext)
        {
            _context = templeteContext;
        }

        public IEnumerable<T> GetAllAsync(Expression<Func<T, bool>> predicate, Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
                   Expression<Func<T, object>>? orderBy = null, string? orderByDirection = OrderBy.Descending, bool includeSoftDeleted = false)
        {
            IQueryable<T> query = AsQueryable(includeSoftDeleted);
                
            if (include is not null)
                query = include(query);

            query = query.Where(predicate);

            if (orderBy is not null)
            {
                if (orderByDirection == OrderBy.Ascending)
                    query = query.OrderBy(orderBy);
                else
                    query = query.OrderByDescending(orderBy);
            }

            return query.ToList();
        }

        public async Task<T?> GetAsync(Expression<Func<T, bool>> predicate,
              Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null, bool includeSoftDeleted = false)
        {
            IQueryable<T> query = AsQueryable(includeSoftDeleted).Where(predicate);

            if (include is not null)
                query = include(query);

            return await query.FirstOrDefaultAsync();
        }


        public async Task AddAsync(T entity)
        {
            _context.SetClinicOnNewRecord(entity);
            await _context.Set<T>().AddAsync(entity);
        }

        public async Task AddAsync(List<T> entity)
        {
            foreach (var record in entity)
                _context.SetClinicOnNewRecord(record);
            await _context.Set<T>().AddRangeAsync(entity);
        }

        public void Update(T entity)
            => _context.Set<T>().Update(entity);

        public void UpdateRange(List<T> entity)
              => _context.Set<T>().UpdateRange(entity);


        public void Delete(T entity) => _context.Remove(entity);


        public bool IsExists(Expression<Func<T, bool>> predicate, bool includeSoftDeleted = false) =>
        AsQueryable(includeSoftDeleted).Any(predicate);

        public IQueryable<T> AsQueryable(bool includeSoftDeleted = false)
        {
            var query = _context.Set<T>().AsQueryable();
            if (includeSoftDeleted)
            {
                query = query.IncludeSoftDeleted();
            }
            return query;
        }
    }
}
