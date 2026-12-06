using Microsoft.EntityFrameworkCore;
using MultiTenantCommerce.Application.Tenancy;

namespace MultiTenantCommerce.Infrastructure.Persistence;

public sealed class PostgresStoreReader(CommerceDbContext db) : IStoreReader
{
    public Task<StoreSummary?> FindActiveAsync(int tenantId, CancellationToken cancellationToken)
    {
        return db.Tenants
            .Where(tenant => tenant.Id == tenantId && tenant.IsActive)
            .Select(tenant => new StoreSummary(tenant.Name, tenant.Slug, tenant.CurrencyCode))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
