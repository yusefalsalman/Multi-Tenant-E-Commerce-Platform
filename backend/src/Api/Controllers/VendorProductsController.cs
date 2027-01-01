using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTenantCommerce.Api.Authorization;
using MultiTenantCommerce.Application.Catalog;
using MultiTenantCommerce.Domain.Catalog;

namespace MultiTenantCommerce.Api.Controllers;

[ApiController]
[Route("api/stores/{storeSlug}/vendor/products")]
[Authorize(Policy = VendorStoreRequirement.PolicyName)]
public sealed class VendorProductsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<VendorProductListItem>>> List(
        CancellationToken cancellationToken, int page = 1, int pageSize = 20, string? search = null, ProductStatus? status = null) =>
        Ok(await sender.Send(new ListVendorProductsQuery(page, pageSize, search, status), cancellationToken));

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CreatedProduct>> Create(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await sender.Send(new CreateProductCommand(request.Name), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, product);
    }

    [HttpPut("{productId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Edit(int productId, EditProductRequest request, CancellationToken cancellationToken)
    {
        var outcome = await sender.Send(new EditProductCommand(productId, request.Name), cancellationToken);
        return ToResponse(outcome);
    }

    [HttpPost("{productId:int}/publish")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Publish(int productId, CancellationToken cancellationToken)
    {
        var outcome = await sender.Send(new PublishProductCommand(productId), cancellationToken);
        return ToResponse(outcome);
    }

    [HttpPost("{productId:int}/archive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Archive(int productId, CancellationToken cancellationToken)
    {
        var outcome = await sender.Send(new ArchiveProductCommand(productId), cancellationToken);
        return ToResponse(outcome);
    }

    [HttpPost("{productId:int}/variants")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreatedVariant>> AddVariant(int productId, AddVariantRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new AddVariantCommand(productId, request.Name, request.Sku, request.UnitPrice), cancellationToken);

        return result.Outcome switch
        {
            AddVariantOutcome.Added => StatusCode(StatusCodes.Status201Created, result.Variant),
            AddVariantOutcome.ProductArchived => Problem(statusCode: StatusCodes.Status409Conflict, detail: "An archived product can't be changed."),
            AddVariantOutcome.SkuTaken => Problem(statusCode: StatusCodes.Status409Conflict, detail: "This store already uses this SKU."),
            _ => Problem(statusCode: StatusCodes.Status404NotFound, detail: "Product not found.")
        };
    }

    [HttpPut("{productId:int}/variants/{variantId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> EditVariant(int productId, int variantId, EditVariantRequest request, CancellationToken cancellationToken)
    {
        var outcome = await sender.Send(new EditVariantCommand(productId, variantId, request.Name, request.Sku, request.UnitPrice), cancellationToken);
        return ToResponse(outcome);
    }

    [HttpPost("{productId:int}/variants/{variantId:int}/archive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ArchiveVariant(int productId, int variantId, CancellationToken cancellationToken)
    {
        var outcome = await sender.Send(new ArchiveVariantCommand(productId, variantId), cancellationToken);
        return ToResponse(outcome);
    }

    [HttpPost("{productId:int}/variants/{variantId:int}/stock-adjustments")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockLevel>> AdjustStock(int productId, int variantId, AdjustStockRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new AdjustStockCommand(productId, variantId, request.QuantityChange, request.Reason!.Value), cancellationToken);

        return result.Outcome switch
        {
            AdjustStockOutcome.Adjusted => Ok(result.Stock),
            AdjustStockOutcome.Archived => Problem(statusCode: StatusCodes.Status409Conflict, detail: "An archived product or variant can't be changed."),
            AdjustStockOutcome.NotEnoughStock => Problem(statusCode: StatusCodes.Status409Conflict, detail: "There isn't enough available stock."),
            AdjustStockOutcome.Conflict => Problem(statusCode: StatusCodes.Status409Conflict, detail: "The stock is changing right now. Try again."),
            _ => Problem(statusCode: StatusCodes.Status404NotFound, detail: "Variant not found.")
        };
    }

    private IActionResult ToResponse(ProductChangeOutcome outcome) => outcome switch
    {
        ProductChangeOutcome.Changed => NoContent(),
        ProductChangeOutcome.Archived => Problem(statusCode: StatusCodes.Status409Conflict, detail: "An archived product or variant can't be changed."),
        ProductChangeOutcome.NotReady => Problem(statusCode: StatusCodes.Status409Conflict, detail: "Add an active variant with a price before publishing."),
        ProductChangeOutcome.Conflict => Problem(statusCode: StatusCodes.Status409Conflict, detail: "Someone else changed this product. Reload and try again."),
        ProductChangeOutcome.SkuTaken => Problem(statusCode: StatusCodes.Status409Conflict, detail: "This store already uses this SKU."),
        ProductChangeOutcome.VariantNotFound => Problem(statusCode: StatusCodes.Status404NotFound, detail: "Variant not found."),
        _ => Problem(statusCode: StatusCodes.Status404NotFound, detail: "Product not found.")
    };

    public sealed record CreateProductRequest(string Name);

    public sealed record EditProductRequest(string Name);

    public sealed record AddVariantRequest(string Name, string Sku, decimal UnitPrice);

    public sealed record EditVariantRequest(string Name, string Sku, decimal UnitPrice);

    // Nullable, so a missing reason is refused instead of becoming the first enum value.
    public sealed record AdjustStockRequest(int QuantityChange, [Required] StockChangeReason? Reason);
}
