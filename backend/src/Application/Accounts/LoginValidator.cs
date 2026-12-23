using FluentValidation;

namespace MultiTenantCommerce.Application.Accounts;

public sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(command => command.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(command => command.Password).NotEmpty().MaximumLength(128);
    }
}
