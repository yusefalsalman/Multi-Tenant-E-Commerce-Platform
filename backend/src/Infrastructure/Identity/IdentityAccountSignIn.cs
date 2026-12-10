using Microsoft.AspNetCore.Identity;
using MultiTenantCommerce.Application.Accounts;

namespace MultiTenantCommerce.Infrastructure.Identity;

public sealed class IdentityAccountSignIn(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signInManager) : IAccountSignIn
{
    public async Task<int?> VerifyCredentialsAsync(string email, string password)
    {
        var user = await users.FindByEmailAsync(email.Trim());
        if (user is null)
        {
            return null;
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);

        return result.Succeeded ? user.Id : null;
    }
}
