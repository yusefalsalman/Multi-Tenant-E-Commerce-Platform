using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed record EditProductCommand(int ProductId, string Name) : IRequest<ProductChangeOutcome>;
