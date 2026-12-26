using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed record ArchiveVariantCommand(int ProductId, int VariantId) : IRequest<ProductChangeOutcome>;
