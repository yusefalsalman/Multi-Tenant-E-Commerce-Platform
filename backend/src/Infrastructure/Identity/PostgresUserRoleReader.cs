using Microsoft.EntityFrameworkCore;
using MultiTenantCommerce.Application.Accounts;
using MultiTenantCommerce.Infrastructure.Persistence;

namespace MultiTenantCommerce.Infrastructure.Identity;

public sealed class PostgresUserRoleReader(CommerceDbContext db) : IUserRoleReader
{
    public async Task<IReadOnlyList<string>> GetRolesAsync(int userId, CancellationToken cancellationToken)
    {
        return await db.UserRoles
            .Where(userRole => userRole.UserId == userId)
            .Join(db.Roles, userRole => userRole.RoleId, role => role.Id, (_, role) => role.Name!)
            .ToListAsync(cancellationToken);
    }
}
