using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed record PublishProductCommand(int ProductId) : IRequest<ProductChangeOutcome>;
