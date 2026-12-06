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
}
