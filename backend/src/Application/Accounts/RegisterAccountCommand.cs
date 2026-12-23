using MediatR;

namespace MultiTenantCommerce.Application.Accounts;

public sealed record RegisterAccountCommand(string DisplayName, string Email, string Password)
    : IRequest<AccountRegistrationResult>
{
    // The default text of a record includes the password.
    public override string ToString() => nameof(RegisterAccountCommand);
}
