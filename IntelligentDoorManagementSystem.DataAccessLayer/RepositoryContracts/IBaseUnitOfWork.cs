using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;

public interface IBaseUnitOfWork : IDisposable
{
    IBaseRepository<TEntity> GetRepositoryByEntity<TEntity>()
        where TEntity : BaseEntity;

    TRepository GetRepository<TRepository>()
        where TRepository : IBaseRepository;

    Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default);
}
