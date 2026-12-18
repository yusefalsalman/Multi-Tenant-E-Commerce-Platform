namespace MultiTenantCommerce.Api.Tenancy;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
internal sealed class SkipTenantResolutionAttribute : Attribute;
