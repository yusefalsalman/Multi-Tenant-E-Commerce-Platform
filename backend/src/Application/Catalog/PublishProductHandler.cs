using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class PublishProductHandler(IProductAdministration products)
    : IRequestHandler<PublishProductCommand, ProductChangeOutcome>
{
    public Task<ProductChangeOutcome> Handle(PublishProductCommand command, CancellationToken cancellationToken) =>
        products.PublishAsync(command.ProductId, cancellationToken);
}
