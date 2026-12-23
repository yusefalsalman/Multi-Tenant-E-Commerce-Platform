using FluentValidation;

namespace MultiTenantCommerce.Application.Platform;

public sealed class CreateStoreValidator : AbstractValidator<CreateStoreCommand>
{
    public CreateStoreValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(100);
        RuleFor(command => command.Slug).NotEmpty().MaximumLength(63);
        RuleFor(command => command.CurrencyCode).NotEmpty().Length(3);
    }
}
