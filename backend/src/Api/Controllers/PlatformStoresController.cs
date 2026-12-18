using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTenantCommerce.Api.Authorization;
using MultiTenantCommerce.Api.Tenancy;
using MultiTenantCommerce.Application.Platform;

namespace MultiTenantCommerce.Api.Controllers;

[ApiController]
[Route("api/platform/stores")]
[Authorize(Policy = AuthorizationPolicies.SuperAdmin)]
[SkipTenantResolution]
public sealed class PlatformStoresController(IStoreAdministration stores) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreatedStore>> Create(CreateStoreRequest request, CancellationToken cancellationToken)
    {
        var result = await stores.CreateAsync(request.Name, request.Slug, request.CurrencyCode, cancellationToken);

        return result.Store is { } store
            ? StatusCode(StatusCodes.Status201Created, store)
            : BadRequest(new { errors = result.Errors });
    }

    [HttpPost("{tenantId:int}/disable")]
    public async Task<IActionResult> Disable(int tenantId, CancellationToken cancellationToken) =>
        await stores.SetActiveAsync(tenantId, isActive: false, cancellationToken) ? NoContent() : NotFound();

    [HttpPost("{tenantId:int}/enable")]
    public async Task<IActionResult> Enable(int tenantId, CancellationToken cancellationToken) =>
        await stores.SetActiveAsync(tenantId, isActive: true, cancellationToken) ? NoContent() : NotFound();

    [HttpPost("{tenantId:int}/vendors")]
    public async Task<IActionResult> AssignVendor(int tenantId, AssignVendorRequest request, CancellationToken cancellationToken)
    {
        var result = await stores.AssignVendorAsync(tenantId, request.Email, cancellationToken);

        return result.Outcome switch
        {
            AssignVendorOutcome.Assigned => StatusCode(StatusCodes.Status201Created, new { tenantId, userId = result.UserId }),
            AssignVendorOutcome.AlreadyAssigned => Conflict(new { message = "This user is already a vendor for this store." }),
            AssignVendorOutcome.StoreNotFound => NotFound(new { message = "Store not found." }),
            _ => NotFound(new { message = "No account uses this email address." })
        };
    }

    [HttpDelete("{tenantId:int}/vendors/{userId:int}")]
    public async Task<IActionResult> RemoveVendor(int tenantId, int userId, CancellationToken cancellationToken) =>
        await stores.RemoveVendorAsync(tenantId, userId, cancellationToken) ? NoContent() : NotFound();

    public sealed record CreateStoreRequest(
        [Required, StringLength(100)] string Name,
        [Required, StringLength(63)] string Slug,
        [Required, StringLength(3, MinimumLength = 3)] string CurrencyCode);

    public sealed record AssignVendorRequest([Required, EmailAddress, StringLength(256)] string Email);
}
