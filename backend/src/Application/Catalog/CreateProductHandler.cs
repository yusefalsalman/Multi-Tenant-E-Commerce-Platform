using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class CreateProductHandler(IProductAdministration products) : IRequestHandler<CreateProductCommand, CreatedProduct>
{
    public Task<CreatedProduct> Handle(CreateProductCommand command, CancellationToken cancellationToken) =>
        products.CreateAsync(command.Name, cancellationToken);
}
