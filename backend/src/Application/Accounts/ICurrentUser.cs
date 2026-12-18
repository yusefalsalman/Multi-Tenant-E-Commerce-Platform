namespace MultiTenantCommerce.Application.Accounts;

public interface ICurrentUser
{
    int? UserId { get; }
}
