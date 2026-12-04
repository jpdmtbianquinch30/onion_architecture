using Microsoft.EntityFrameworkCore;
using OnionArchitecture.Domain.Entities;
using OnionArchitecture.Domain.Interfaces;
using OnionArchitecture.Infrastructure.Persistence;

namespace OnionArchitecture.Infrastructure.Repositories;

public class ProductRepository(AppDbContext context)
    : GenericRepository<Product>(context), IProductRepository
{
    public async Task<IReadOnlyList<Product>> GetByCategoryAsync(
        int categoryId,
        CancellationToken cancellationToken = default) =>
        await DbSet.AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.CategoryId == categoryId)
            .ToListAsync(cancellationToken);

    // AsNoTracking : la lecture seule n'a pas besoin du change tracker.
    public async Task<Product?> GetWithCategoryAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        await DbSet.AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
}
