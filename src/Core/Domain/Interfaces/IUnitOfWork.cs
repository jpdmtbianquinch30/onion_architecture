namespace OnionArchitecture.Domain.Interfaces;

// CORRECTION : IUnitOfWork n'herite plus de IDisposable.
// Le DbContext est cree ET libere par le conteneur DI (AddDbContext = scoped).
// L'ancien Dispose() provoquait une double liberation du contexte.
public interface IUnitOfWork
{
    IProductRepository Products { get; }

    ICategoryRepository Categories { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
