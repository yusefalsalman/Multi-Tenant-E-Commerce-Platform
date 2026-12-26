namespace MultiTenantCommerce.Domain.Catalog;

public sealed class ProductVariant
{
    public ProductVariant(int tenantId, int productId, string name, string sku, decimal unitPrice)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tenantId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(productId);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        ArgumentOutOfRangeException.ThrowIfNegative(unitPrice);

        TenantId = tenantId;
        ProductId = productId;
        Name = name.Trim();
        Sku = sku.Trim().ToUpperInvariant();
        UnitPrice = unitPrice;
    }

    public int Id { get; private set; }
    public int TenantId { get; private set; }
    public int ProductId { get; private set; }
    public string Name { get; private set; }
    public string Sku { get; private set; }
    public decimal UnitPrice { get; private set; }
    public bool IsActive { get; private set; } = true;

    // Returns false if the variant is archived.
    public bool Edit(string name, string sku, decimal unitPrice)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        ArgumentOutOfRangeException.ThrowIfNegative(unitPrice);

        if (!IsActive)
        {
            return false;
        }

        Name = name.Trim();
        Sku = sku.Trim().ToUpperInvariant();
        UnitPrice = unitPrice;
        return true;
    }

    public void Archive() => IsActive = false;
}
