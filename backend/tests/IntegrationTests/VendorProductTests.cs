using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MultiTenantCommerce.Application.Catalog;
using MultiTenantCommerce.Domain.Catalog;
using MultiTenantCommerce.Infrastructure.Persistence;

namespace MultiTenantCommerce.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class VendorProductTests(CommerceApiFactory api) : ApiTestBase(api)
{
    [Fact]
    public async Task Vendor_can_create_a_draft_product()
    {
        var vendor = await LoginAsVendorAsync("maya@test.local", "product-store-a");

        var response = await vendor.PostAsJsonAsync("/api/stores/product-store-a/vendor/products", new { name = " Dark Roast " });
        var product = await response.Content.ReadFromJsonAsync<CreatedProduct>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(product!.Id > 0);
        Assert.Equal("Dark Roast", product.Name);
        Assert.Equal("Draft", product.Status);
    }

    [Fact]
    public async Task Product_name_is_required()
    {
        var vendor = await LoginAsVendorAsync("adam@test.local", "product-store-b");

        var response = await vendor.PostAsJsonAsync("/api/stores/product-store-b/vendor/products", new { name = "" });

        AssertProblem(HttpStatusCode.BadRequest, response);
    }

    [Fact]
    public async Task Only_the_store_vendor_can_create_a_product()
    {
        var admin = await LoginAsAdminAsync();
        await CreateStoreAsync(admin, "product-store-c");
        var otherVendor = await LoginAsVendorAsync("zaid@test.local", "product-store-d");
        const string url = "/api/stores/product-store-c/vendor/products";
        var product = new { name = "Not allowed" };

        var visitorResponse = await Api.CreateClient().PostAsJsonAsync(url, product);
        var otherVendorResponse = await otherVendor.PostAsJsonAsync(url, product);
        var adminResponse = await admin.PostAsJsonAsync(url, product);
        var missingStoreResponse = await otherVendor.PostAsJsonAsync("/api/stores/no-such-store/vendor/products", product);

        AssertProblem(HttpStatusCode.Unauthorized, visitorResponse);
        AssertProblem(HttpStatusCode.Forbidden, otherVendorResponse);
        AssertProblem(HttpStatusCode.Forbidden, adminResponse);
        AssertProblem(HttpStatusCode.NotFound, missingStoreResponse);
    }

    [Fact]
    public async Task Vendor_can_edit_only_their_own_product()
    {
        var owner = await LoginAsVendorAsync("dana@test.local", "product-store-e");
        var otherVendor = await LoginAsVendorAsync("fadi@test.local", "product-store-f");
        var productId = await CreateProductAsync(owner, "product-store-e", "Old name");

        var otherResponse = await otherVendor.PutAsJsonAsync($"/api/stores/product-store-f/vendor/products/{productId}", new { name = "Stolen" });
        var nameAfterOther = await ReadProductNameAsync(productId);
        var ownerResponse = await owner.PutAsJsonAsync($"/api/stores/product-store-e/vendor/products/{productId}", new { name = "New name" });
        var nameAfterOwner = await ReadProductNameAsync(productId);

        AssertProblem(HttpStatusCode.NotFound, otherResponse);
        Assert.Equal("Old name", nameAfterOther);
        Assert.Equal(HttpStatusCode.NoContent, ownerResponse.StatusCode);
        Assert.Equal("New name", nameAfterOwner);
    }

    [Fact]
    public async Task Edited_name_is_required()
    {
        var vendor = await LoginAsVendorAsync("hala@test.local", "product-store-g");
        var productId = await CreateProductAsync(vendor, "product-store-g", "Green Tea");

        var response = await vendor.PutAsJsonAsync($"/api/stores/product-store-g/vendor/products/{productId}", new { name = "" });

        AssertProblem(HttpStatusCode.BadRequest, response);
    }

    [Fact]
    public async Task Product_needs_a_priced_active_variant_to_be_published()
    {
        var vendor = await LoginAsVendorAsync("rana@test.local", "product-store-h");
        var productId = await CreateProductAsync(vendor, "product-store-h", "Dark Roast");
        var url = $"/api/stores/product-store-h/vendor/products/{productId}/publish";

        var withoutVariant = await vendor.PostAsync(url, null);
        await AddVariantAsync(productId, "FREE", price: 0, isActive: true);
        await AddVariantAsync(productId, "OLD", price: 10, isActive: false);
        var withoutSellableVariant = await vendor.PostAsync(url, null);
        var statusBefore = await ReadProductStatusAsync(productId);
        await AddVariantAsync(productId, "BAG", price: 10, isActive: true);
        var ready = await vendor.PostAsync(url, null);
        var statusAfter = await ReadProductStatusAsync(productId);

        AssertProblem(HttpStatusCode.Conflict, withoutVariant);
        AssertProblem(HttpStatusCode.Conflict, withoutSellableVariant);
        Assert.Equal(ProductStatus.Draft, statusBefore);
        Assert.Equal(HttpStatusCode.NoContent, ready.StatusCode);
        Assert.Equal(ProductStatus.Published, statusAfter);
    }

    [Fact]
    public async Task Publish_cannot_overwrite_an_archive_from_the_same_moment()
    {
        var vendor = await LoginAsVendorAsync("tala@test.local", "product-store-i");
        var productId = await CreateProductAsync(vendor, "product-store-i", "Dark Roast");
        await AddVariantAsync(productId, "BAG", price: 10, isActive: true);

        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();
        await using var archive = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"UPDATE products SET status = 'Archived' WHERE product_id = {productId}");

        // Publish still reads Draft, then waits to save until the archive is committed.
        var publish = vendor.PostAsync($"/api/stores/product-store-i/vendor/products/{productId}/publish", null);
        await WaitForBlockedSaveAsync(db);
        await archive.CommitAsync();
        var response = await publish;

        AssertProblem(HttpStatusCode.Conflict, response);
        Assert.Contains("Someone else changed this product", await response.Content.ReadAsStringAsync());
        Assert.Equal(ProductStatus.Archived, await ReadProductStatusAsync(productId));
    }

    [Fact]
    public async Task Archived_product_cannot_be_changed()
    {
        var vendor = await LoginAsVendorAsync("nour@test.local", "product-store-j");
        var productId = await CreateProductAsync(vendor, "product-store-j", "Dark Roast");
        await AddVariantAsync(productId, "BAG", price: 10, isActive: true);
        var url = $"/api/stores/product-store-j/vendor/products/{productId}";

        var archive = await vendor.PostAsync($"{url}/archive", null);
        var archiveAgain = await vendor.PostAsync($"{url}/archive", null);
        var edit = await vendor.PutAsJsonAsync(url, new { name = "New name" });
        var publish = await vendor.PostAsync($"{url}/publish", null);

        Assert.Equal(HttpStatusCode.NoContent, archive.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, archiveAgain.StatusCode);
        AssertProblem(HttpStatusCode.Conflict, edit);
        AssertProblem(HttpStatusCode.Conflict, publish);
        Assert.Equal("Dark Roast", await ReadProductNameAsync(productId));
        Assert.Equal(ProductStatus.Archived, await ReadProductStatusAsync(productId));
    }

    [Fact]
    public async Task Vendor_cannot_archive_another_stores_product()
    {
        var owner = await LoginAsVendorAsync("kareem@test.local", "product-store-k");
        var otherVendor = await LoginAsVendorAsync("salma@test.local", "product-store-l");
        var productId = await CreateProductAsync(owner, "product-store-k", "Dark Roast");

        var response = await otherVendor.PostAsync($"/api/stores/product-store-l/vendor/products/{productId}/archive", null);

        AssertProblem(HttpStatusCode.NotFound, response);
        Assert.Equal(ProductStatus.Draft, await ReadProductStatusAsync(productId));
    }

    // Writes the database directly, because the API refuses a variant with no price.
    private async Task AddVariantAsync(int productId, string sku, decimal price, bool isActive)
    {
        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();

        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO product_variants (tenant_id, product_id, name, sku, unit_price, is_active)
            SELECT tenant_id, product_id, {sku}, {sku}, {price}, {isActive} FROM products WHERE product_id = {productId}
            """);
    }

    // Reads the database directly, because there is no endpoint that shows a product yet.
    private async Task<string> ReadProductNameAsync(int productId)
    {
        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();

        return await db.Products.IgnoreQueryFilters()
            .Where(product => product.Id == productId)
            .Select(product => product.Name)
            .SingleAsync();
    }
}
