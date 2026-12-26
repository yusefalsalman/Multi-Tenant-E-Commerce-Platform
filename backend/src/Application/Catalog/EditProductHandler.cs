using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class EditProductHandler(IProductAdministration products)
    : IRequestHandler<EditProductCommand, ProductChangeOutcome>
{
    public Task<ProductChangeOutcome> Handle(EditProductCommand command, CancellationToken cancellationToken) =>
        products.RenameAsync(command.ProductId, command.Name, cancellationToken);
}
