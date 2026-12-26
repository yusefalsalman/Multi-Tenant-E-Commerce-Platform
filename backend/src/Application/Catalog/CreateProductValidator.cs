using FluentValidation;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
    }
}
