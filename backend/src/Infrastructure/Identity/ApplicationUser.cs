using Microsoft.AspNetCore.Identity;

namespace MultiTenantCommerce.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<int>
{
    public string DisplayName { get; set; } = string.Empty;
}
