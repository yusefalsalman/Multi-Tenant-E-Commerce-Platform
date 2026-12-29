using MultiTenantCommerce.Domain.Catalog;

namespace MultiTenantCommerce.Application.Catalog;

public sealed record ProductListItem(int Id, string Name, decimal LowestPrice);

// Customers see only whether a variant is in stock, never how many are left.
public sealed record ProductVariantItem(int Id, string Name, decimal Price, bool InStock);

public sealed record ProductDetails(int Id, string Name, IReadOnlyList<ProductVariantItem> Variants);

// LowestPrice is null while a product has no active variants.
public sealed record VendorProductListItem(int Id, string Name, string Status, int ActiveVariants, decimal? LowestPrice);

public sealed record StockListItem(int ProductId, string ProductName, int VariantId, string VariantName, string Sku, int OnHand, int Reserved, int Available);

public interface IProductCatalogReader
{
    Task<PagedResult<ProductListItem>> ListPublishedAsync(int page, int pageSize, string? search, ProductSort sort, CancellationToken cancellationToken);

    Task<ProductDetails?> FindPublishedAsync(int productId, CancellationToken cancellationToken);

    Task<PagedResult<VendorProductListItem>> ListAllAsync(int page, int pageSize, string? search, ProductStatus? status, CancellationToken cancellationToken);

    Task<PagedResult<StockListItem>> ListStockAsync(int page, int pageSize, string? search, CancellationToken cancellationToken);
}
