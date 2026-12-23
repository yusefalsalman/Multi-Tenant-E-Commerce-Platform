using FluentValidation;

namespace MultiTenantCommerce.Application.Platform;

public sealed class AssignVendorValidator : AbstractValidator<AssignVendorCommand>
{
    public AssignVendorValidator()
    {
        RuleFor(command => command.Email).NotEmpty().EmailAddress().MaximumLength(256);
    }
}
