namespace MultiTenantCommerce.Application.Tenancy;

public sealed record StoreSummary(string Name, string Slug, string CurrencyCode);

public interface IStoreReader
{
    Task<StoreSummary?> FindActiveAsync(int tenantId, CancellationToken cancellationToken);
}
