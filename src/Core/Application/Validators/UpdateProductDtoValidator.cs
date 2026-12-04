using FluentValidation;
using OnionArchitecture.Application.DTOs;

namespace OnionArchitecture.Application.Validators;

// CORRECTION : l'ancien code ne validait le prix QUE lors de la creation.
// Un PUT avec price = -5 passait sans erreur.
public class UpdateProductDtoValidator : AbstractValidator<UpdateProductDto>
{
    public UpdateProductDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Stock).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CategoryId).GreaterThan(0);
    }
}
