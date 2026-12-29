using FluentValidation;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class ListVendorProductsValidator : AbstractValidator<ListVendorProductsQuery>
{
    public ListVendorProductsValidator()
    {
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
        RuleFor(query => query.Search).MaximumLength(100);
        RuleFor(query => query.Status).IsInEnum();
    }
}
