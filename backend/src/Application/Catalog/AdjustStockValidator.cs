using FluentValidation;
using MultiTenantCommerce.Domain.Catalog;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class AdjustStockValidator : AbstractValidator<AdjustStockCommand>
{
    public AdjustStockValidator()
    {
        RuleFor(command => command.QuantityChange).NotEqual(0).InclusiveBetween(-1_000_000, 1_000_000);

        RuleFor(command => command.Reason).IsInEnum();

        RuleFor(command => command.QuantityChange).GreaterThan(0)
            .When(command => command.Reason is StockChangeReason.NewDelivery or StockChangeReason.CustomerReturn);

        RuleFor(command => command.QuantityChange).LessThan(0)
            .When(command => command.Reason is StockChangeReason.Damaged or StockChangeReason.Lost);
    }
}
