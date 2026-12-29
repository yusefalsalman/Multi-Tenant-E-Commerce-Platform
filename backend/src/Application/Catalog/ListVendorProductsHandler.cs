using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class ListVendorProductsHandler(IProductCatalogReader catalog) : IRequestHandler<ListVendorProductsQuery, PagedResult<VendorProductListItem>>
{
    public Task<PagedResult<VendorProductListItem>> Handle(ListVendorProductsQuery query, CancellationToken cancellationToken) =>
        catalog.ListAllAsync(query.Page, query.PageSize, query.Search, query.Status, cancellationToken);
}
