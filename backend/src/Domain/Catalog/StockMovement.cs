namespace MultiTenantCommerce.Domain.Catalog;

public enum StockChangeReason { NewDelivery, CustomerReturn, Damaged, Lost, CountCorrection }

public sealed class StockMovement
{
    public long Id { get; init; }
    public int TenantId { get; init; }
    public int ProductVariantId { get; init; }
    public int QuantityChange { get; init; }
    public StockChangeReason Reason { get; init; }
    public int? ChangedBy { get; init; }
    public DateTime OccurredAt { get; init; }
}
