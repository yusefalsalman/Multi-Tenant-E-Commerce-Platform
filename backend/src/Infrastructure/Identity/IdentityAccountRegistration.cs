using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MultiTenantCommerce.Application.Accounts;
using Npgsql;

namespace MultiTenantCommerce.Infrastructure.Identity;

public sealed class IdentityAccountRegistration(UserManager<ApplicationUser> users) : IAccountRegistration
{
    public async Task<AccountRegistrationResult> RegisterAsync(string displayName, string email, string password)
    {
        var user = new ApplicationUser
        {
            DisplayName = displayName.Trim(),
            Email = email.Trim(),
            UserName = Guid.NewGuid().ToString("N")
        };

        IdentityResult result;
        try
        {
            result = await users.CreateAsync(user, password);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "EmailIndex"
            })
        {
            return new AccountRegistrationResult(null, ["An account already uses this email address."]);
        }

        return result.Succeeded
            ? new AccountRegistrationResult(new RegisteredAccount(user.Id, user.Email!, user.DisplayName), [])
            : new AccountRegistrationResult(null, result.Errors.Select(error => error.Description).ToArray());
    }
}
