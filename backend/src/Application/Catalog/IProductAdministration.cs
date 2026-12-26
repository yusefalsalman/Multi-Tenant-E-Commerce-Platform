namespace MultiTenantCommerce.Application.Catalog;

public sealed record CreatedProduct(int Id, string Name, string Status);

public enum ProductChangeOutcome { Changed, NotFound, Archived, NotReady, Conflict, VariantNotFound, SkuTaken }

public sealed record CreatedVariant(int Id, int ProductId, string Name, string Sku, decimal UnitPrice);

public enum AddVariantOutcome { Added, ProductNotFound, ProductArchived, SkuTaken }

public sealed record AddVariantResult(AddVariantOutcome Outcome, CreatedVariant? Variant);

public interface IProductAdministration
{
    Task<CreatedProduct> CreateAsync(string name, CancellationToken cancellationToken);

    Task<ProductChangeOutcome> RenameAsync(int productId, string name, CancellationToken cancellationToken);

    Task<ProductChangeOutcome> PublishAsync(int productId, CancellationToken cancellationToken);

    Task<ProductChangeOutcome> ArchiveAsync(int productId, CancellationToken cancellationToken);

    Task<AddVariantResult> AddVariantAsync(int productId, string name, string sku, decimal unitPrice, CancellationToken cancellationToken);

    Task<ProductChangeOutcome> EditVariantAsync(int productId, int variantId, string name, string sku, decimal unitPrice, CancellationToken cancellationToken);

    // Archiving the last variant that can be sold moves a published product back to draft.
    Task<ProductChangeOutcome> ArchiveVariantAsync(int productId, int variantId, CancellationToken cancellationToken);
}
