using MediatR;

namespace MultiTenantCommerce.Application.Accounts;

public sealed class RegisterAccountHandler(IAccountRegistration accounts)
    : IRequestHandler<RegisterAccountCommand, AccountRegistrationResult>
{
    public Task<AccountRegistrationResult> Handle(RegisterAccountCommand command, CancellationToken cancellationToken) =>
        accounts.RegisterAsync(command.DisplayName, command.Email, command.Password);
}
