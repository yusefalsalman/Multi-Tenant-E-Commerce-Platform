using MultiTenantCommerce.Application.Accounts;

namespace MultiTenantCommerce.Api.Auth;

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public int? UserId =>
        int.TryParse(accessor.HttpContext?.User.FindFirst("sub")?.Value, out var userId) ? userId : null;
}
