using MultiTenantCommerce.Application.Tenancy;

namespace MultiTenantCommerce.Api.Tenancy;

internal sealed class TenantContext : ICurrentTenant
{
    public int? TenantId { get; private set; }

    public void SetTenant(int tenantId)
    {
        TenantId = tenantId;
    }
}
