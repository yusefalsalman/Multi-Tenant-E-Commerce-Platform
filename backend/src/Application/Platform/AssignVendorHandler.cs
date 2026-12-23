using MediatR;

namespace MultiTenantCommerce.Application.Platform;

public sealed class AssignVendorHandler(IStoreAdministration stores)
    : IRequestHandler<AssignVendorCommand, AssignVendorResult>
{
    public Task<AssignVendorResult> Handle(AssignVendorCommand command, CancellationToken cancellationToken) =>
        stores.AssignVendorAsync(command.TenantId, command.Email, cancellationToken);
}
