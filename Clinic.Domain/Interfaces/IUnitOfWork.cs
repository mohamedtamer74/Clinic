using Microsoft.EntityFrameworkCore.Storage;

namespace Clinic.Domain.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IBaseRepository<TEntity> Repository<TEntity>() where TEntity : EntityBase;

        Task<int> Complete();
        Task<IDbContextTransaction> BeginTransactionAsync();
    }
}
