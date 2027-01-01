using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTenantCommerce.Api.Authorization;
using MultiTenantCommerce.Application.Catalog;

namespace MultiTenantCommerce.Api.Controllers;

[ApiController]
[Route("api/stores/{storeSlug}/vendor/stock")]
[Authorize(Policy = VendorStoreRequirement.PolicyName)]
public sealed class VendorStockController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<StockListItem>>> List(
        CancellationToken cancellationToken, int page = 1, int pageSize = 20, string? search = null) =>
        Ok(await sender.Send(new ListStockQuery(page, pageSize, search), cancellationToken));
}
