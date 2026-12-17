using Microsoft.EntityFrameworkCore;
using MultiTenantCommerce.Application.Tenancy;

namespace MultiTenantCommerce.Infrastructure.Persistence;

public sealed class PostgresTenantMembershipReader(CommerceDbContext db) : ITenantMembershipReader
{
    public Task<bool> ExistsAsync(int userId, int tenantId, CancellationToken cancellationToken)
    {
        return db.TenantMemberships.AnyAsync(
            membership => membership.UserId == userId
                && membership.TenantId == tenantId,
            cancellationToken);
    }
}
