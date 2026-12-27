using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MultiTenantCommerce.Application.Accounts;
using MultiTenantCommerce.Application.Tenancy;
using MultiTenantCommerce.Domain.Catalog;
using MultiTenantCommerce.Domain.Tenancy;
using MultiTenantCommerce.Infrastructure.Auditing;
using MultiTenantCommerce.Infrastructure.Identity;
using CatalogInventory = MultiTenantCommerce.Domain.Catalog.Inventory;

namespace MultiTenantCommerce.Infrastructure.Persistence;

public sealed class CommerceDbContext : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>
{
    private readonly ICurrentTenant _currentTenant;

    public CommerceDbContext(DbContextOptions<CommerceDbContext> options, ICurrentTenant currentTenant) : base(options)
    {
        _currentTenant = currentTenant;
    }

    private int? CurrentTenantId => _currentTenant.TenantId;

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<Inventory> Inventory => Set<Inventory>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    internal DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    internal DbSet<TenantMembership> TenantMemberships => Set<TenantMembership>();
    internal DbSet<AuditLogEntry> AuditLog => Set<AuditLogEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new ApplicationUserConfiguration());
        modelBuilder.ApplyConfiguration(new RefreshTokenConfiguration());
        modelBuilder.ApplyConfiguration(new TenantConfiguration());
        modelBuilder.ApplyConfiguration(new TenantMembershipConfiguration());
        modelBuilder.ApplyConfiguration(new ProductConfiguration());
        modelBuilder.ApplyConfiguration(new ProductVariantConfiguration());
        modelBuilder.ApplyConfiguration(new InventoryConfiguration());
        modelBuilder.ApplyConfiguration(new StockMovementConfiguration());
        modelBuilder.ApplyConfiguration(new AuditLogEntryConfiguration());

        modelBuilder.Entity<IdentityRole<int>>().HasData(
            new IdentityRole<int>
            {
                Id = 1,
                Name = PlatformRoles.Customer,
                NormalizedName = "CUSTOMER",
                ConcurrencyStamp = "a3c1c2e4-6f0e-4d8b-9a61-1b2f0c9d7e10"
            },
            new IdentityRole<int>
            {
                Id = 2,
                Name = PlatformRoles.SuperAdmin,
                NormalizedName = "SUPERADMIN",
                ConcurrencyStamp = "5d7e9b42-2c8a-4f3e-8b17-6e4a0d2c9f31"
            });

        modelBuilder.Entity<Product>().HasQueryFilter(product => product.TenantId == CurrentTenantId);
        modelBuilder.Entity<ProductVariant>().HasQueryFilter(variant => variant.TenantId == CurrentTenantId);
        modelBuilder.Entity<Inventory>().HasQueryFilter(stock => stock.TenantId == CurrentTenantId);
        modelBuilder.Entity<StockMovement>().HasQueryFilter(movement => movement.TenantId == CurrentTenantId);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnsureCatalogWritesBelongToTenant();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnsureCatalogWritesBelongToTenant();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void EnsureCatalogWritesBelongToTenant()
    {
        var currentTenantId = CurrentTenantId;
        const string tenantIdProperty = nameof(Product.TenantId);

        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is not (Product or ProductVariant or CatalogInventory or StockMovement) ||
                entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }

            var tenantId = entry.CurrentValues.GetValue<int>(tenantIdProperty);

            if (currentTenantId is null ||
                tenantId != currentTenantId ||
                (entry.State != EntityState.Added &&
                 entry.OriginalValues.GetValue<int>(tenantIdProperty) != currentTenantId))
            {
                throw new InvalidOperationException(
                    "Catalog writes require ownership by the current store.");
            }
        }
    }
}
