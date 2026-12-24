using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MultiTenantCommerce.IntegrationTests;

// Exists only in the tests, until the real vendor endpoints are built.
[ApiController]
[Route("api/stores/{storeSlug}/vendor-check")]
public sealed class VendorCheckController : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = "VendorStoreAccess")]
    public IActionResult Get() => Ok();
}
