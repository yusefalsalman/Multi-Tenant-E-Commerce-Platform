using MediatR;

namespace MultiTenantCommerce.Application.Accounts;

public sealed class LoginHandler(
    IAccountSignIn signIn,
    IRefreshSessionService refreshSessions,
    IUserRoleReader roles) : IRequestHandler<LoginCommand, LoginResult?>
{
    public async Task<LoginResult?> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        if (await signIn.VerifyCredentialsAsync(command.Email, command.Password) is not int userId)
        {
            return null;
        }

        var refreshToken = await refreshSessions.CreateAsync(userId, cancellationToken);
        var userRoles = await roles.GetRolesAsync(userId, cancellationToken);
        return new LoginResult(userId, userRoles, refreshToken);
    }
}
