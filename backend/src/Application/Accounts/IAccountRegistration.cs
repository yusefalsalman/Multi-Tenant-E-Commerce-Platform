namespace MultiTenantCommerce.Application.Accounts;

public sealed record RegisteredAccount(int Id, string Email, string DisplayName);

public sealed record AccountRegistrationResult(RegisteredAccount? Account, IReadOnlyList<string> Errors);

public interface IAccountRegistration
{
    Task<AccountRegistrationResult> RegisterAsync(string displayName, string email, string password);
}
