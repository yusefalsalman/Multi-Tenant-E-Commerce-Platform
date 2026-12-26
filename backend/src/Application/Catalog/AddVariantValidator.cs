using FluentValidation;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class AddVariantValidator : AbstractValidator<AddVariantCommand>
{
    public AddVariantValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Sku).NotEmpty().MaximumLength(64);
        RuleFor(command => command.UnitPrice).GreaterThan(0).PrecisionScale(12, 3, ignoreTrailingZeros: true);
    }
}
