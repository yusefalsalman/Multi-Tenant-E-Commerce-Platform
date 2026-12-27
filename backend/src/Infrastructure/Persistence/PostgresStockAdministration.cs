using Microsoft.EntityFrameworkCore;
using MultiTenantCommerce.Application.Accounts;
using MultiTenantCommerce.Application.Catalog;
using MultiTenantCommerce.Domain.Catalog;

namespace MultiTenantCommerce.Infrastructure.Persistence;

public sealed class PostgresStockAdministration(
    CommerceDbContext db,
    ICurrentUser currentUser) : IStockAdministration
{
    public async Task<AdjustStockResult> AdjustAsync(int productId, int variantId, int quantityChange, StockChangeReason reason, CancellationToken cancellationToken)
    {
        var variant = await db.ProductVariants.SingleOrDefaultAsync(
            variant => variant.Id == variantId && variant.ProductId == productId, cancellationToken);
        if (variant is null)
        {
            return new AdjustStockResult(AdjustStockOutcome.VariantNotFound, null);
        }

        var product = await db.Products.SingleAsync(product => product.Id == productId, cancellationToken);
        if (!variant.IsActive || product.Status == ProductStatus.Archived)
        {
            return new AdjustStockResult(AdjustStockOutcome.Archived, null);
        }

        // Every variant gets its stock row when it's added.
        var stock = await db.Inventory.SingleAsync(stock => stock.ProductVariantId == variantId, cancellationToken);
        if (!stock.Adjust(quantityChange))
        {
            return new AdjustStockResult(AdjustStockOutcome.NotEnoughStock, null);
        }

        db.StockMovements.Add(new StockMovement
        {
            TenantId = stock.TenantId,
            ProductVariantId = variantId,
            QuantityChange = quantityChange,
            Reason = reason,
            ChangedBy = currentUser.UserId,
            OccurredAt = DateTime.UtcNow
        });

        // One save, so the new quantity and its history row are stored together.
        await db.SaveChangesAsync(cancellationToken);

        return new AdjustStockResult(
            AdjustStockOutcome.Adjusted,
            new StockLevel(variantId, stock.QuantityOnHand, stock.QuantityReserved, stock.QuantityAvailable));
    }
}
