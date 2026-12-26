using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class ArchiveProductHandler(IProductAdministration products)
    : IRequestHandler<ArchiveProductCommand, ProductChangeOutcome>
{
    public Task<ProductChangeOutcome> Handle(ArchiveProductCommand command, CancellationToken cancellationToken) =>
        products.ArchiveAsync(command.ProductId, cancellationToken);
}
