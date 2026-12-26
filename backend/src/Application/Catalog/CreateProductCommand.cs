using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed record CreateProductCommand(string Name) : IRequest<CreatedProduct>;
