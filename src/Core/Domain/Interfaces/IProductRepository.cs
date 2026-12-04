using OnionArchitecture.Domain.Entities;

namespace OnionArchitecture.Domain.Interfaces;

public interface IProductRepository : IGenericRepository<Product>
{
    Task<IReadOnlyList<Product>> GetByCategoryAsync(int categoryId, CancellationToken cancellationToken = default);

    Task<Product?> GetWithCategoryAsync(int id, CancellationToken cancellationToken = default);
}
