using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed record AddVariantCommand(int ProductId, string Name, string Sku, decimal UnitPrice) : IRequest<AddVariantResult>;
