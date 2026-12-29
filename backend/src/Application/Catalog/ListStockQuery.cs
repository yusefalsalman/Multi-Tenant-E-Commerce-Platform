using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed record ListStockQuery(int Page, int PageSize, string? Search) : IRequest<PagedResult<StockListItem>>;
