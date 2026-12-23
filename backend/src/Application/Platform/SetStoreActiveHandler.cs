using MediatR;

namespace MultiTenantCommerce.Application.Platform;

public sealed class SetStoreActiveHandler(IStoreAdministration stores)
    : IRequestHandler<SetStoreActiveCommand, bool>
{
    public Task<bool> Handle(SetStoreActiveCommand command, CancellationToken cancellationToken) =>
        stores.SetActiveAsync(command.TenantId, command.IsActive, cancellationToken);
}
