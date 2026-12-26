using FluentValidation;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class EditProductValidator : AbstractValidator<EditProductCommand>
{
    public EditProductValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
    }
}
