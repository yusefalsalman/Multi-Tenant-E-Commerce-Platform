using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class ListProductsHandler(IProductCatalogReader catalog) : IRequestHandler<ListProductsQuery, PagedResult<ProductListItem>>
{
    public Task<PagedResult<ProductListItem>> Handle(ListProductsQuery query, CancellationToken cancellationToken) =>
        catalog.ListPublishedAsync(query.Page, query.PageSize, query.Search, query.Sort, cancellationToken);
}
