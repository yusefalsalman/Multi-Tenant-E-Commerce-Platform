namespace MultiTenantCommerce.Application.Tenancy;

public interface ICurrentTenant
{
    int? TenantId { get; }
}