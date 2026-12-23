using MediatR;

namespace MultiTenantCommerce.Application.Platform;

// Returns false if there was no such membership.
public sealed record RemoveVendorCommand(int TenantId, int UserId) : IRequest<bool>;
