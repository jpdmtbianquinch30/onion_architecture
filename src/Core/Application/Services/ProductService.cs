using AutoMapper;
using FluentValidation;
using OnionArchitecture.Application.DTOs;
using OnionArchitecture.Application.Events;
using OnionArchitecture.Application.Interfaces;
using OnionArchitecture.Domain.Entities;
using OnionArchitecture.Domain.Exceptions;
using OnionArchitecture.Domain.Interfaces;

namespace OnionArchitecture.Application.Services;

public class ProductService(
    IUnitOfWork unitOfWork,
    IMapper mapper,
    IValidator<CreateProductDto> createValidator,
    IValidator<UpdateProductDto> updateValidator,
    IProductEventPublisher eventPublisher,
    ICurrentUser currentUser) : IProductService
{
    public async Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var products = await unitOfWork.Products.GetAllAsync(cancellationToken);
        return mapper.Map<IReadOnlyList<ProductDto>>(products);
    }

    public async Task<ProductDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await unitOfWork.Products.GetWithCategoryAsync(id, cancellationToken)
                      ?? throw new NotFoundException(nameof(Product), id);

        return mapper.Map<ProductDto>(product);
    }

    public async Task<IReadOnlyList<ProductDto>> GetByCategoryAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        var products = await unitOfWork.Products.GetByCategoryAsync(categoryId, cancellationToken);
        return mapper.Map<IReadOnlyList<ProductDto>>(products);
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto dto, CancellationToken cancellationToken = default)
    {
        await ValidateAsync(createValidator, dto, cancellationToken);

        var categoryExists = await unitOfWork.Categories
            .ExistsAsync(c => c.Id == dto.CategoryId, cancellationToken);

        if (!categoryExists)
        {
            throw new NotFoundException(nameof(Category), dto.CategoryId);
        }

        var entity = mapper.Map<Product>(dto);

        await unitOfWork.Products.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // On relit avec le join pour que categoryName soit renseigné dans le 201.
        var created = await GetByIdAsync(entity.Id, cancellationToken);

        await eventPublisher.PublishAsync(
            ProductEvent.Of(ProductEventTypes.Created, created.Id, created.Name, created.Price,
                created.Stock, created.CategoryId, currentUser.UserName),
            cancellationToken);

        return created;
    }

    public async Task UpdateAsync(int id, UpdateProductDto dto, CancellationToken cancellationToken = default)
    {
        await ValidateAsync(updateValidator, dto, cancellationToken);

        var entity = await unitOfWork.Products.GetByIdAsync(id, cancellationToken)
                     ?? throw new NotFoundException(nameof(Product), id);

        var categoryExists = await unitOfWork.Categories
            .ExistsAsync(c => c.Id == dto.CategoryId, cancellationToken);

        if (!categoryExists)
        {
            throw new NotFoundException(nameof(Category), dto.CategoryId);
        }

        // Surcharge Map(source, destination) : met à jour l'entité existante
        // (remplace l'ancien dto.ApplyTo(entity)).
        mapper.Map(dto, entity);

        unitOfWork.Products.Update(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await eventPublisher.PublishAsync(
            ProductEvent.Of(ProductEventTypes.Updated, entity.Id, entity.Name, entity.Price,
                entity.Stock, entity.CategoryId, currentUser.UserName),
            cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await unitOfWork.Products.GetByIdAsync(id, cancellationToken)
                     ?? throw new NotFoundException(nameof(Product), id);

        unitOfWork.Products.Remove(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await eventPublisher.PublishAsync(
            ProductEvent.Of(ProductEventTypes.Deleted, entity.Id, entity.Name, entity.Price,
                entity.Stock, entity.CategoryId, currentUser.UserName),
            cancellationToken);
    }

    private static async Task ValidateAsync<T>(IValidator<T> validator, T dto, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(dto, cancellationToken);

        if (result.IsValid)
        {
            return;
        }

        var errors = result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

        throw new ValidationAppException(errors);
    }
}
