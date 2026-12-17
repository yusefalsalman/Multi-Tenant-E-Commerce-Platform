using Microsoft.AspNetCore.Authorization;
using MultiTenantCommerce.Application.Tenancy;

namespace MultiTenantCommerce.Api.Authorization;

internal sealed class VendorStoreRequirement : IAuthorizationRequirement
{
    public const string PolicyName = "VendorStoreAccess";
}

internal sealed class VendorStoreAccessHandler(ICurrentTenant currentTenant, ITenantMembershipReader memberships) : AuthorizationHandler<VendorStoreRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, VendorStoreRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true ||
            context.Resource is not HttpContext httpContext ||
            currentTenant.TenantId is not int tenantId ||
            !int.TryParse(context.User.FindFirst("sub")?.Value, out var userId))
        {
            return;
        }

        if (await memberships.ExistsAsync(userId, tenantId, httpContext.RequestAborted))
        {
            context.Succeed(requirement);
        }
    }
}
