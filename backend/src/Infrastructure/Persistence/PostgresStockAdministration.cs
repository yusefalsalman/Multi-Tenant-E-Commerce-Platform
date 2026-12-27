using Microsoft.EntityFrameworkCore;
using MultiTenantCommerce.Application.Accounts;
using MultiTenantCommerce.Application.Catalog;
using MultiTenantCommerce.Domain.Catalog;

namespace MultiTenantCommerce.Infrastructure.Persistence;

public sealed class PostgresStockAdministration(
    CommerceDbContext db,
    ICurrentUser currentUser) : IStockAdministration
{
    private const int MaxAttempts = 3;

    public async Task<AdjustStockResult> AdjustAsync(int productId, int variantId, int quantityChange, StockChangeReason reason, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                return await TryAdjustAsync(productId, variantId, quantityChange, reason, cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                // Another request changed the stock first. Forget what we read and try again.
                db.ChangeTracker.Clear();
            }
        }

        return new AdjustStockResult(AdjustStockOutcome.Conflict, null);
    }

    private async Task<AdjustStockResult> TryAdjustAsync(int productId, int variantId, int quantityChange, StockChangeReason reason, CancellationToken cancellationToken)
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

        return new AdjustStockResult(AdjustStockOutcome.Adjusted, new StockLevel(variantId, stock.QuantityOnHand, stock.QuantityReserved, stock.QuantityAvailable));
    }
}
