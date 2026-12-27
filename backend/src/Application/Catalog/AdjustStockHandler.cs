using MediatR;

namespace MultiTenantCommerce.Application.Catalog;

public sealed class AdjustStockHandler(IStockAdministration stock) : IRequestHandler<AdjustStockCommand, AdjustStockResult>
{
    public Task<AdjustStockResult> Handle(AdjustStockCommand command, CancellationToken cancellationToken) =>
        stock.AdjustAsync(
            command.ProductId, command.VariantId, command.QuantityChange, command.Reason, cancellationToken);
}
