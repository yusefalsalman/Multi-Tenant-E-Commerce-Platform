using MultiTenantCommerce.Application.Tenancy;

namespace MultiTenantCommerce.Api.Tenancy;

internal sealed class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TenantResolutionMiddleware> _logger;

    public TenantResolutionMiddleware(RequestDelegate next, ILogger<TenantResolutionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ITenantLookup tenantLookup, TenantContext tenantContext)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<SkipTenantResolutionAttribute>() is not null)
        {
            await _next(context);
            return;
        }

        var storeSlug = context.Request.RouteValues["storeSlug"] as string;

        if (string.IsNullOrWhiteSpace(storeSlug))
        {
            await _next(context);
            return;
        }

        _logger.LogDebug("Read store slug {StoreSlug} from the request route", storeSlug);

        var tenantId = await tenantLookup.FindActiveTenantIdBySlugAsync(storeSlug, context.RequestAborted);

        if (tenantId is null)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        tenantContext.SetTenant(tenantId.Value);
        await _next(context);
    }
}
