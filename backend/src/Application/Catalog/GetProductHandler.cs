using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class GetProductHandler(IProductCatalogReader catalog) : IRequestHandler<GetProductQuery, ProductDetails?>
{
    public Task<ProductDetails?> Handle(GetProductQuery query, CancellationToken cancellationToken) =>
        catalog.FindPublishedAsync(query.ProductId, cancellationToken);
}
