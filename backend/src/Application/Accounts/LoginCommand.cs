using MediatR;

namespace MultiTenantCommerce.Application.Accounts;

// Returns null if the email or password is wrong.
public sealed record LoginCommand(string Email, string Password) : IRequest<LoginResult?>
{
    // The default text of a record includes the password.
    public override string ToString() => nameof(LoginCommand);
}

public sealed record LoginResult(int UserId, IReadOnlyList<string> Roles, IssuedRefreshToken RefreshToken);
