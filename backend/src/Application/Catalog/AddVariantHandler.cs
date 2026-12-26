using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class AddVariantHandler(IProductAdministration products) : IRequestHandler<AddVariantCommand, AddVariantResult>
{
    public Task<AddVariantResult> Handle(AddVariantCommand command, CancellationToken cancellationToken) =>
        products.AddVariantAsync(command.ProductId, command.Name, command.Sku, command.UnitPrice, cancellationToken);
}
