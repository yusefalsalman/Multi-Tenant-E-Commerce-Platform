using Microsoft.EntityFrameworkCore;
using MultiTenantCommerce.Application.Catalog;
using MultiTenantCommerce.Application.Tenancy;
using MultiTenantCommerce.Domain.Catalog;
using Npgsql;

namespace MultiTenantCommerce.Infrastructure.Persistence;

public sealed class PostgresProductAdministration(
    CommerceDbContext db,
    ICurrentTenant currentTenant) : IProductAdministration
{
    public async Task<CreatedProduct> CreateAsync(string name, CancellationToken cancellationToken)
    {
        var tenantId = currentTenant.TenantId
            ?? throw new InvalidOperationException("Products can only be created inside a store.");

        var product = new Product(tenantId, name);

        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);

        return new CreatedProduct(product.Id, product.Name, product.Status.ToString());
    }

    public async Task<ProductChangeOutcome> RenameAsync(int productId, string name, CancellationToken cancellationToken)
    {
        var product = await db.Products.SingleOrDefaultAsync(product => product.Id == productId, cancellationToken);
        if (product is null)
        {
            return ProductChangeOutcome.NotFound;
        }

        if (!product.Rename(name))
        {
            return ProductChangeOutcome.Archived;
        }

        return await SaveChangeAsync(cancellationToken);
    }

    public async Task<ProductChangeOutcome> PublishAsync(int productId, CancellationToken cancellationToken)
    {
        var product = await db.Products.SingleOrDefaultAsync(product => product.Id == productId, cancellationToken);
        if (product is null)
        {
            return ProductChangeOutcome.NotFound;
        }

        if (product.Status == ProductStatus.Archived)
        {
            return ProductChangeOutcome.Archived;
        }

        // Already published: nothing changes.
        if (product.Status == ProductStatus.Published)
        {
            return ProductChangeOutcome.Changed;
        }

        var hasSellableVariant = await db.ProductVariants.AnyAsync(
            variant => variant.ProductId == productId && variant.IsActive && variant.UnitPrice > 0,
            cancellationToken);

        if (!product.Publish(hasSellableVariant))
        {
            return ProductChangeOutcome.NotReady;
        }

        return await SaveChangeAsync(cancellationToken);
    }

    public async Task<ProductChangeOutcome> ArchiveAsync(int productId, CancellationToken cancellationToken)
    {
        var product = await db.Products.SingleOrDefaultAsync(product => product.Id == productId, cancellationToken);
        if (product is null)
        {
            return ProductChangeOutcome.NotFound;
        }

        product.Archive();
        return await SaveChangeAsync(cancellationToken);
    }

    public async Task<AddVariantResult> AddVariantAsync(int productId, string name, string sku, decimal unitPrice, CancellationToken cancellationToken)
    {
        var product = await db.Products.SingleOrDefaultAsync(product => product.Id == productId, cancellationToken);
        if (product is null)
        {
            return new AddVariantResult(AddVariantOutcome.ProductNotFound, null);
        }

        if (product.Status == ProductStatus.Archived)
        {
            return new AddVariantResult(AddVariantOutcome.ProductArchived, null);
        }

        var variant = new ProductVariant(product.TenantId, product.Id, name, sku, unitPrice);

        // The variant's ID exists only after the first save, so both saves share one transaction.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        db.ProductVariants.Add(variant);

        if (await SaveChangeAsync(cancellationToken) == ProductChangeOutcome.SkuTaken)
        {
            return new AddVariantResult(AddVariantOutcome.SkuTaken, null);
        }

        db.Inventory.Add(new Inventory(variant.TenantId, variant.Id, quantityOnHand: 0));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new AddVariantResult(AddVariantOutcome.Added, new CreatedVariant(variant.Id, variant.ProductId, variant.Name, variant.Sku, variant.UnitPrice));
    }

    public async Task<ProductChangeOutcome> EditVariantAsync(int productId, int variantId, string name, string sku, decimal unitPrice, CancellationToken cancellationToken)
    {
        var product = await db.Products.SingleOrDefaultAsync(product => product.Id == productId, cancellationToken);
        if (product is null)
        {
            return ProductChangeOutcome.NotFound;
        }

        if (product.Status == ProductStatus.Archived)
        {
            return ProductChangeOutcome.Archived;
        }

        var variant = await db.ProductVariants.SingleOrDefaultAsync(
            variant => variant.Id == variantId && variant.ProductId == productId, cancellationToken);
        if (variant is null)
        {
            return ProductChangeOutcome.VariantNotFound;
        }

        if (!variant.Edit(name, sku, unitPrice))
        {
            return ProductChangeOutcome.Archived;
        }

        return await SaveChangeAsync(cancellationToken);
    }

    public async Task<ProductChangeOutcome> ArchiveVariantAsync(int productId, int variantId, CancellationToken cancellationToken)
    {
        var product = await db.Products.SingleOrDefaultAsync(product => product.Id == productId, cancellationToken);
        if (product is null)
        {
            return ProductChangeOutcome.NotFound;
        }

        if (product.Status == ProductStatus.Archived)
        {
            return ProductChangeOutcome.Archived;
        }

        var variant = await db.ProductVariants.SingleOrDefaultAsync(
            variant => variant.Id == variantId && variant.ProductId == productId, cancellationToken);
        if (variant is null)
        {
            return ProductChangeOutcome.VariantNotFound;
        }

        // Already archived: nothing changes.
        if (!variant.IsActive)
        {
            return ProductChangeOutcome.Changed;
        }

        var hasOtherSellableVariant = await db.ProductVariants.AnyAsync(
            other => other.ProductId == productId && other.Id != variantId && other.IsActive && other.UnitPrice > 0,
            cancellationToken);

        variant.Archive();

        if (!hasOtherSellableVariant)
        {
            product.Unpublish();
        }

        // Check the product's xmin even if its status didn't change. Otherwise two requests
        // could archive the last two variants together and leave the product published.
        db.Entry(product).Property(product => product.Status).IsModified = true;

        return await SaveChangeAsync(cancellationToken);
    }

    private async Task<ProductChangeOutcome> SaveChangeAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return ProductChangeOutcome.Changed;
        }
        catch (DbUpdateConcurrencyException)
        {
            return ProductChangeOutcome.Conflict; // another request changed it first
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_product_variants_tenant_id_sku"
            })
        {
            return ProductChangeOutcome.SkuTaken;
        }
    }
}
