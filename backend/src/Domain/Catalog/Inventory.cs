namespace MultiTenantCommerce.Domain.Catalog;

public sealed class Inventory
{
    public Inventory(
        int tenantId,
        int productVariantId,
        int quantityOnHand,
        int quantityReserved = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tenantId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(productVariantId);
        ArgumentOutOfRangeException.ThrowIfNegative(quantityOnHand);
        ArgumentOutOfRangeException.ThrowIfNegative(quantityReserved);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(quantityReserved, quantityOnHand);

        TenantId = tenantId;
        ProductVariantId = productVariantId;
        QuantityOnHand = quantityOnHand;
        QuantityReserved = quantityReserved;
    }

    public int TenantId { get; private set; }
    public int ProductVariantId { get; private set; }
    public int QuantityOnHand { get; private set; }
    public int QuantityReserved { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    public int? CreatedBy { get; private set; }
    public int? UpdatedBy { get; private set; }

    public int QuantityAvailable => QuantityOnHand - QuantityReserved;

    // Returns false if the change would take stock that is reserved for orders.
    public bool Adjust(int quantityChange)
    {
        var newQuantity = QuantityOnHand + quantityChange;
        if (newQuantity < QuantityReserved)
        {
            return false;
        }

        QuantityOnHand = newQuantity;
        return true;
    }
}
