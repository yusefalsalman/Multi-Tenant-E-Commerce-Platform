using MediatR;

namespace MultiTenantCommerce.Application.Platform;

// Returns false if the store doesn't exist.
public sealed record SetStoreActiveCommand(int TenantId, bool IsActive) : IRequest<bool>;
