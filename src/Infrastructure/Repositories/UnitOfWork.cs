using OnionArchitecture.Domain.Interfaces;
using OnionArchitecture.Infrastructure.Persistence;

namespace OnionArchitecture.Infrastructure.Repositories;

// CORRECTION MAJEURE : plus de Dispose() ici.
// Le DbContext appartient au conteneur DI (scope de la requete HTTP) :
// le liberer ici provoquait un ObjectDisposedException des qu'un autre
// service utilisait le meme contexte apres coup.
public class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    private IProductRepository? _products;
    private ICategoryRepository? _categories;

    public IProductRepository Products => _products ??= new ProductRepository(context);

    public ICategoryRepository Categories => _categories ??= new CategoryRepository(context);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);
}
