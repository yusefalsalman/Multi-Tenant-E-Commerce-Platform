using MediatR;

namespace MultiTenantCommerce.Application.Platform;

public sealed record CreateStoreCommand(string Name, string Slug, string CurrencyCode) : IRequest<CreateStoreResult>;
