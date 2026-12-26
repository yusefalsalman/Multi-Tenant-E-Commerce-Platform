using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed record ArchiveProductCommand(int ProductId) : IRequest<ProductChangeOutcome>;
