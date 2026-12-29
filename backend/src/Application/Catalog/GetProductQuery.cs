using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed record GetProductQuery(int ProductId) : IRequest<ProductDetails?>;
