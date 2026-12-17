namespace MultiTenantCommerce.Application.Accounts;

public interface IUserRoleReader
{
    Task<IReadOnlyList<string>> GetRolesAsync(int userId, CancellationToken cancellationToken);
}
