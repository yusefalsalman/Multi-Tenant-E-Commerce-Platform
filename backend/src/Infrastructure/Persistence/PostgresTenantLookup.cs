using Microsoft.EntityFrameworkCore;
using MultiTenantCommerce.Application.Tenancy;

namespace MultiTenantCommerce.Infrastructure.Persistence;

public sealed class PostgresTenantLookup : ITenantLookup
{
    private readonly CommerceDbContext _db;

    public PostgresTenantLookup(CommerceDbContext db)
    {
        _db = db;
    }

    public Task<int?> FindActiveTenantIdBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        return _db.Tenants
            .Where(tenant => tenant.Slug == slug && tenant.IsActive)
            .Select(tenant => (int?)tenant.Id)
            .SingleOrDefaultAsync(cancellationToken);
    }
}
