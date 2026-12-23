using MediatR;

namespace MultiTenantCommerce.Application.Platform;

public sealed class RemoveVendorHandler(IStoreAdministration stores)
    : IRequestHandler<RemoveVendorCommand, bool>
{
    public Task<bool> Handle(RemoveVendorCommand command, CancellationToken cancellationToken) =>
        stores.RemoveVendorAsync(command.TenantId, command.UserId, cancellationToken);
}
