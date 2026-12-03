namespace MultiTenantCommerce.Application.Tenancy;

public interface ITenantLookup
{
    Task<int?> FindActiveTenantIdBySlugAsync(string slug, CancellationToken cancellationToken);
}