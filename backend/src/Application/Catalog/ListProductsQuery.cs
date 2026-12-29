using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public enum ProductSort { Name, PriceLow, PriceHigh }

public sealed record ListProductsQuery(int Page, int PageSize, string? Search, ProductSort Sort) : IRequest<PagedResult<ProductListItem>>;
