using Microsoft.AspNetCore.Mvc;
using MultiTenantCommerce.Application.Tenancy;

namespace MultiTenantCommerce.Api.Controllers;

[ApiController]
[Route("api/stores")]
public sealed class StoresController(ICurrentTenant currentTenant, IStoreReader storeReader) : ControllerBase
{
    [HttpGet("{storeSlug}")]
    public async Task<ActionResult<StoreSummary>> GetStore(CancellationToken cancellationToken)
    {
        if (currentTenant.TenantId is not int tenantId)
        {
            return NotFound();
        }

        var store = await storeReader.FindActiveAsync(tenantId, cancellationToken);
        return store is null ? NotFound() : Ok(store);
    }
}
