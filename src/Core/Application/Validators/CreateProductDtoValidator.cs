using FluentValidation;
using OnionArchitecture.Application.DTOs;

namespace OnionArchitecture.Application.Validators;

public class CreateProductDtoValidator : AbstractValidator<CreateProductDto>
{
    public CreateProductDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Le nom est obligatoire.")
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .MaximumLength(1000);

        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0).WithMessage("Le prix ne peut pas etre negatif.");

        RuleFor(x => x.Stock)
            .GreaterThanOrEqualTo(0).WithMessage("Le stock ne peut pas etre negatif.");

        RuleFor(x => x.CategoryId)
            .GreaterThan(0).WithMessage("CategoryId est obligatoire.");
    }
}
