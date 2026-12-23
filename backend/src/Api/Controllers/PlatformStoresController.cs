using MediatR;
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
public sealed class PlatformStoresController(ISender sender) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreatedStore>> Create(CreateStoreRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new CreateStoreCommand(request.Name, request.Slug, request.CurrencyCode), cancellationToken);

        return result.Store is { } store
            ? StatusCode(StatusCodes.Status201Created, store)
            : Problem(statusCode: StatusCodes.Status400BadRequest, detail: string.Join(" ", result.Errors));
    }

    [HttpPost("{tenantId:int}/disable")]
    public async Task<IActionResult> Disable(int tenantId, CancellationToken cancellationToken) =>
        await sender.Send(new SetStoreActiveCommand(tenantId, IsActive: false), cancellationToken) ? NoContent() : NotFound();

    [HttpPost("{tenantId:int}/enable")]
    public async Task<IActionResult> Enable(int tenantId, CancellationToken cancellationToken) =>
        await sender.Send(new SetStoreActiveCommand(tenantId, IsActive: true), cancellationToken) ? NoContent() : NotFound();

    [HttpPost("{tenantId:int}/vendors")]
    public async Task<IActionResult> AssignVendor(int tenantId, AssignVendorRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new AssignVendorCommand(tenantId, request.Email), cancellationToken);

        return result.Outcome switch
        {
            AssignVendorOutcome.Assigned => StatusCode(StatusCodes.Status201Created, new { tenantId, userId = result.UserId }),
            AssignVendorOutcome.AlreadyAssigned => Problem(statusCode: StatusCodes.Status409Conflict, detail: "This user is already a vendor for this store."),
            AssignVendorOutcome.StoreNotFound => Problem(statusCode: StatusCodes.Status404NotFound, detail: "Store not found."),
            _ => Problem(statusCode: StatusCodes.Status404NotFound, detail: "No account uses this email address.")
        };
    }

    [HttpDelete("{tenantId:int}/vendors/{userId:int}")]
    public async Task<IActionResult> RemoveVendor(int tenantId, int userId, CancellationToken cancellationToken) =>
        await sender.Send(new RemoveVendorCommand(tenantId, userId), cancellationToken) ? NoContent() : NotFound();

    public sealed record CreateStoreRequest(string Name, string Slug, string CurrencyCode);

    public sealed record AssignVendorRequest(string Email);
}
