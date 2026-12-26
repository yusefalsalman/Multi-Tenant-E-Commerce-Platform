using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed record EditVariantCommand(int ProductId, int VariantId, string Name, string Sku, decimal UnitPrice)
    : IRequest<ProductChangeOutcome>;
