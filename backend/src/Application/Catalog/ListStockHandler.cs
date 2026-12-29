using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class ListStockHandler(IProductCatalogReader catalog) : IRequestHandler<ListStockQuery, PagedResult<StockListItem>>
{
    public Task<PagedResult<StockListItem>> Handle(ListStockQuery query, CancellationToken cancellationToken) =>
        catalog.ListStockAsync(query.Page, query.PageSize, query.Search, cancellationToken);
}
