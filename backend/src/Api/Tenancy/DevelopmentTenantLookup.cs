using MultiTenantCommerce.Application.Tenancy;

namespace MultiTenantCommerce.Api.Tenancy;

internal sealed class DevelopmentTenantLookup : ITenantLookup
{
    private static readonly Dictionary<string, (int Id, bool IsActive)> Stores =
        new(StringComparer.Ordinal)
        {
            ["coffee-shop"] = (5, true),
            ["coffee-tea"] = (9, true),
            ["closed-shop"] = (12, false)
        };

    public Task<int?> FindActiveTenantIdBySlugAsync(
        string slug,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        int? tenantId = Stores.TryGetValue(slug, out var store) && store.IsActive
            ? store.Id
            : null;

        return Task.FromResult(tenantId);
    }
}
