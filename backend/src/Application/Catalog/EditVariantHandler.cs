using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class EditVariantHandler(IProductAdministration products) : IRequestHandler<EditVariantCommand, ProductChangeOutcome>
{
    public Task<ProductChangeOutcome> Handle(EditVariantCommand command, CancellationToken cancellationToken) =>
        products.EditVariantAsync(
            command.ProductId, command.VariantId, command.Name, command.Sku, command.UnitPrice, cancellationToken);
}
