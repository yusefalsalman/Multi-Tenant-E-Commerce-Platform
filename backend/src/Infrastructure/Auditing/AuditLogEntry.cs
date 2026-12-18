namespace MultiTenantCommerce.Infrastructure.Auditing;

internal sealed class AuditLogEntry
{
    public long Id { get; init; }
    public int? ActorUserId { get; init; }
    public string Action { get; init; } = string.Empty;
    public int TenantId { get; init; }
    public int? TargetUserId { get; init; }
    public DateTime OccurredAt { get; init; }
}

internal static class AuditActions
{
    public const string StoreCreated = "StoreCreated";
    public const string StoreDisabled = "StoreDisabled";
    public const string StoreEnabled = "StoreEnabled";
    public const string VendorAssigned = "VendorAssigned";
    public const string VendorRemoved = "VendorRemoved";
}
