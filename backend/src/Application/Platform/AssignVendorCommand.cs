using MediatR;

namespace MultiTenantCommerce.Application.Platform;

public sealed record AssignVendorCommand(int TenantId, string Email) : IRequest<AssignVendorResult>;
