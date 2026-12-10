namespace MultiTenantCommerce.Application.Accounts;

public interface IAccountSignIn
{
    Task<int?> VerifyCredentialsAsync(string email, string password);
}
