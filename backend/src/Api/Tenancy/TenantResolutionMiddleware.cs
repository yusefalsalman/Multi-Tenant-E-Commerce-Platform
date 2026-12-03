namespace MultiTenantCommerce.Api.Tenancy;

internal sealed class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TenantResolutionMiddleware> _logger;

    public TenantResolutionMiddleware(
        RequestDelegate next,
        ILogger<TenantResolutionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var storeSlug = context.Request.RouteValues["storeSlug"] as string;

        if (!string.IsNullOrWhiteSpace(storeSlug))
        {
            _logger.LogDebug("Read store slug {StoreSlug} from the request route", storeSlug);
        }

        await _next(context);
    }
}
