using MediatR;
using MultiTenantCommerce.Domain.Catalog;

namespace MultiTenantCommerce.Application.Catalog;

public sealed record ListVendorProductsQuery(int Page, int PageSize, string? Search, ProductStatus? Status)
    : IRequest<PagedResult<VendorProductListItem>>;
