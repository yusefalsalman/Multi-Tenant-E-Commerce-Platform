namespace MultiTenantCommerce.Domain.Catalog;

public sealed class Product
{
    public Product(int tenantId, string name)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tenantId);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        TenantId = tenantId;
        Name = name.Trim();
    }

    public int Id { get; private set; }
    public int TenantId { get; private set; }
    public string Name { get; private set; }
    public ProductStatus Status { get; private set; } = ProductStatus.Draft;

    // Returns false if the product is archived.
    public bool Rename(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (Status == ProductStatus.Archived)
        {
            return false;
        }

        Name = name.Trim();
        return true;
    }

    // Returns false if the product can't be published.
    public bool Publish(bool hasSellableVariant)
    {
        if (Status != ProductStatus.Draft || !hasSellableVariant)
        {
            return false;
        }

        Status = ProductStatus.Published;
        return true;
    }

    public void Unpublish()
    {
        if (Status == ProductStatus.Published)
        {
            Status = ProductStatus.Draft;
        }
    }

    public void Archive() => Status = ProductStatus.Archived;
}
