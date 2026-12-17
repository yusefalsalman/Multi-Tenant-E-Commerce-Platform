namespace MultiTenantCommerce.Infrastructure.Identity;

internal sealed class TenantMembership
{
    public int UserId { get; init; }
    public int TenantId { get; init; }
}
