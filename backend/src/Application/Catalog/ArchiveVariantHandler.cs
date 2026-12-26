using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class ArchiveVariantHandler(IProductAdministration products)
    : IRequestHandler<ArchiveVariantCommand, ProductChangeOutcome>
{
    public Task<ProductChangeOutcome> Handle(ArchiveVariantCommand command, CancellationToken cancellationToken) =>
        products.ArchiveVariantAsync(command.ProductId, command.VariantId, cancellationToken);
}
