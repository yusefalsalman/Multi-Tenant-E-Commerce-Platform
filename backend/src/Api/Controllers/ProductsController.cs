using MediatR;
using Microsoft.AspNetCore.Mvc;
using MultiTenantCommerce.Application.Catalog;

namespace MultiTenantCommerce.Api.Controllers;

// Public: anyone can browse a store without signing in.
[ApiController]
[Route("api/stores/{storeSlug}/products")]
public sealed class ProductsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<ProductListItem>>> List(
        CancellationToken cancellationToken, int page = 1, int pageSize = 20, string? search = null, ProductSort sort = ProductSort.Name) =>
        Ok(await sender.Send(new ListProductsQuery(page, pageSize, search, sort), cancellationToken));

    [HttpGet("{productId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDetails>> Get(int productId, CancellationToken cancellationToken)
    {
        var product = await sender.Send(new GetProductQuery(productId), cancellationToken);
        return product is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Product was not found.")
            : Ok(product);
    }
}
