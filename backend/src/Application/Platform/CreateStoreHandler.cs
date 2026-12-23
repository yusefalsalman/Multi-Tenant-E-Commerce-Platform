using MediatR;

namespace MultiTenantCommerce.Application.Platform;

public sealed class CreateStoreHandler(IStoreAdministration stores)
    : IRequestHandler<CreateStoreCommand, CreateStoreResult>
{
    public Task<CreateStoreResult> Handle(CreateStoreCommand command, CancellationToken cancellationToken) =>
        stores.CreateAsync(command.Name, command.Slug, command.CurrencyCode, cancellationToken);
}
