using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MultiTenantCommerce.Application.Accounts;
using MultiTenantCommerce.Infrastructure.Persistence;
using Npgsql;

namespace MultiTenantCommerce.Infrastructure.Identity;

public sealed class IdentityAccountRegistration(
    UserManager<ApplicationUser> users,
    CommerceDbContext db) : IAccountRegistration
{
    public async Task<AccountRegistrationResult> RegisterAsync(string displayName, string email, string password)
    {
        var user = new ApplicationUser
        {
            DisplayName = displayName.Trim(),
            Email = email.Trim(),
            UserName = Guid.NewGuid().ToString("N")
        };

        await using var transaction = await db.Database.BeginTransactionAsync();

        IdentityResult result;
        try
        {
            result = await users.CreateAsync(user, password);
            if (result.Succeeded)
            {
                result = await users.AddToRoleAsync(user, PlatformRoles.Customer);
            }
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

        if (!result.Succeeded)
        {
            // No commit → the transaction rolls back when it's disposed.
            return new AccountRegistrationResult(null, result.Errors.Select(error => error.Description).ToArray());
        }

        await transaction.CommitAsync();
        return new AccountRegistrationResult(new RegisteredAccount(user.Id, user.Email!, user.DisplayName), []);
    }
}
