using MultiTenantCommerce.Domain.Catalog;

namespace MultiTenantCommerce.Application.Catalog;

public sealed record StockLevel(int VariantId, int OnHand, int Reserved, int Available);

public enum AdjustStockOutcome { Adjusted, VariantNotFound, Archived, NotEnoughStock, Conflict }

public sealed record AdjustStockResult(AdjustStockOutcome Outcome, StockLevel? Stock);

public interface IStockAdministration
{
    Task<AdjustStockResult> AdjustAsync(int productId, int variantId, int quantityChange, StockChangeReason reason, CancellationToken cancellationToken);
}
