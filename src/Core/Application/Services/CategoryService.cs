using AutoMapper;
using FluentValidation;
using OnionArchitecture.Application.DTOs;
using OnionArchitecture.Application.Interfaces;
using OnionArchitecture.Domain.Entities;
using OnionArchitecture.Domain.Exceptions;
using OnionArchitecture.Domain.Interfaces;

namespace OnionArchitecture.Application.Services;

public class CategoryService(
    IUnitOfWork unitOfWork,
    IMapper mapper,
    IValidator<CreateCategoryDto> createValidator) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var categories = await unitOfWork.Categories.GetAllAsync(cancellationToken);
        return mapper.Map<IReadOnlyList<CategoryDto>>(categories);
    }

    public async Task<CategoryDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await unitOfWork.Categories.GetByIdAsync(id, cancellationToken)
                       ?? throw new NotFoundException(nameof(Category), id);

        return mapper.Map<CategoryDto>(category);
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryDto dto, CancellationToken cancellationToken = default)
    {
        var result = await createValidator.ValidateAsync(dto, cancellationToken);

        if (!result.IsValid)
        {
            var errors = result.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

            throw new ValidationAppException(errors);
        }

        if (await unitOfWork.Categories.NameExistsAsync(dto.Name.Trim(), cancellationToken))
        {
            throw new ValidationAppException($"La categorie \"{dto.Name.Trim()}\" existe deja.");
        }

        var entity = mapper.Map<Category>(dto);

        await unitOfWork.Categories.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return mapper.Map<CategoryDto>(entity);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await unitOfWork.Categories.GetByIdAsync(id, cancellationToken)
                     ?? throw new NotFoundException(nameof(Category), id);

        unitOfWork.Categories.Remove(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
