using Clinic.Domain.Interfaces;
using Clinic.Infrastructure.DataConfig;
using Clinic.Infrastructure.Repositories;
using System.Collections;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _templeteContext;
    private Hashtable _repositories;

    public UnitOfWork(ApplicationDbContext templeteContext)
    {
        _templeteContext = templeteContext;
        _repositories = new Hashtable(); // هنا الصح
    }
    public async Task<int> Complete()
    {
        return await _templeteContext.SaveChangesAsync();
    }

    public Task<IDbContextTransaction> BeginTransactionAsync()
        => _templeteContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

    public IBaseRepository<TEntity> Repository<TEntity>() where TEntity : EntityBase
    {
        var type = typeof(TEntity).Name;

        if (!_repositories.ContainsKey(type))
        {
            var repoType = typeof(BaseRepository<>);

            var repoInstance = Activator.CreateInstance(
                repoType.MakeGenericType(typeof(TEntity)),
                _templeteContext);

            _repositories.Add(type, repoInstance);
        }

        return (IBaseRepository<TEntity>)_repositories[type];
    }

    public void Dispose()
    {
        _templeteContext.Dispose();
    }
}
