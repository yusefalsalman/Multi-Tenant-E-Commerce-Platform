namespace MultiTenantCommerce.Application.Tenancy;

public interface ITenantMembershipReader
{
    Task<bool> ExistsAsync(int userId, int tenantId, CancellationToken cancellationToken);
}
