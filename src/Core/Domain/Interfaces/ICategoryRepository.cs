using OnionArchitecture.Domain.Entities;

namespace OnionArchitecture.Domain.Interfaces;

public interface ICategoryRepository : IGenericRepository<Category>
{
    Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken = default);
}
