using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MultiTenantCommerce.Domain.Catalog;

namespace MultiTenantCommerce.Infrastructure.Persistence;

public sealed class InventoryAuditInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        StampInventory(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        StampInventory(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private static void StampInventory(DbContext? db)
    {
        if (db is null)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;

        foreach (var entry in db.ChangeTracker.Entries<Inventory>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(stock => stock.CreatedAt).CurrentValue = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(stock => stock.CreatedAt).IsModified = false;
                entry.Property(stock => stock.UpdatedAt).CurrentValue = now;
            }
        }
    }
}
