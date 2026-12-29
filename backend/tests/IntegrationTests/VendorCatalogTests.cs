using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MultiTenantCommerce.Application.Catalog;
using MultiTenantCommerce.Infrastructure.Persistence;

namespace MultiTenantCommerce.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class VendorCatalogTests(CommerceApiFactory api) : ApiTestBase(api)
{
    [Fact]
    public async Task Vendor_sees_every_product_of_the_store()
    {
        const string slug = "list-store-a";
        var vendor = await LoginAsVendorAsync("list-a@test.local", slug);
        var otherVendor = await LoginAsVendorAsync("list-b@test.local", "list-store-b");
        await CreateProductAsync(otherVendor, "list-store-b", "Other store product");
        var empty = await CreateProductAsync(vendor, slug, "A no variants");
        var published = await CreateProductAsync(vendor, slug, "B published");
        await AddVariantAsync(vendor, slug, published, "LIST-1", 40);
        await AddVariantAsync(vendor, slug, published, "LIST-2", 15.5m);
        await PostAsync(vendor, slug, $"{published}/publish");
        var archived = await CreateProductAsync(vendor, slug, "C archived");
        await PostAsync(vendor, slug, $"{archived}/archive");

        var all = await ListAsync(vendor, slug);
        var drafts = await ListAsync(vendor, slug, "?status=Draft");
        var found = await ListAsync(vendor, slug, "?search=ARCH");
        var second = await ListAsync(vendor, slug, "?page=2&pageSize=2");

        Assert.Equal(
            [
                new VendorProductListItem(empty, "A no variants", "Draft", 0, null),
                new VendorProductListItem(published, "B published", "Published", 2, 15.5m),
                new VendorProductListItem(archived, "C archived", "Archived", 0, null)
            ],
            all.Items);
        Assert.Equal((1, 20, 3), (all.Page, all.PageSize, all.TotalCount));
        Assert.Equal((empty, 1), (Assert.Single(drafts.Items).Id, drafts.TotalCount));
        Assert.Equal((archived, 1), (Assert.Single(found.Items).Id, found.TotalCount));
        Assert.Equal((archived, 3), (Assert.Single(second.Items).Id, second.TotalCount));
    }

    [Fact]
    public async Task Archived_variants_are_not_counted()
    {
        const string slug = "list-store-c";
        var vendor = await LoginAsVendorAsync("list-c@test.local", slug);
        var productId = await CreateProductAsync(vendor, slug, "Dark Roast");
        await AddVariantAsync(vendor, slug, productId, "KEEP", 40);
        var archived = await AddVariantAsync(vendor, slug, productId, "OLD", 5);
        await PostAsync(vendor, slug, $"{productId}/variants/{archived}/archive");

        var products = await ListAsync(vendor, slug);

        Assert.Equal(new VendorProductListItem(productId, "Dark Roast", "Draft", 1, 40), Assert.Single(products.Items));
    }

    [Fact]
    public async Task Only_the_store_vendor_can_list_its_products()
    {
        const string url = "/api/stores/list-store-d/vendor/products";
        await LoginAsVendorAsync("list-d@test.local", "list-store-d");
        var otherVendor = await LoginAsVendorAsync("list-e@test.local", "list-store-e");

        AssertProblem(HttpStatusCode.Unauthorized, await Api.CreateClient().GetAsync(url));
        AssertProblem(HttpStatusCode.Forbidden, await otherVendor.GetAsync(url));
    }

    [Fact]
    public async Task Invalid_filters_are_refused()
    {
        const string slug = "list-store-f";
        var vendor = await LoginAsVendorAsync("list-f@test.local", slug);

        foreach (var query in new[] { "?status=Magic", "?status=99", "?page=0", "?pageSize=101" })
        {
            AssertProblem(HttpStatusCode.BadRequest, await vendor.GetAsync($"/api/stores/{slug}/vendor/products{query}"));
        }
    }

    [Fact]
    public async Task Vendor_sees_stock_with_the_lowest_first()
    {
        const string slug = "stock-list-a";
        var vendor = await LoginAsVendorAsync("stock-list-a@test.local", slug);
        var otherVendor = await LoginAsVendorAsync("stock-list-b@test.local", "stock-list-b");
        var otherProduct = await CreateProductAsync(otherVendor, "stock-list-b", "Other store product");
        await AddVariantAsync(otherVendor, "stock-list-b", otherProduct, "OTHER", 10);
        var coffee = await CreateProductAsync(vendor, slug, "Dark Roast");
        var full = await AddVariantAsync(vendor, slug, coffee, "DR-FULL", 40);
        var low = await AddVariantAsync(vendor, slug, coffee, "DR-LOW", 40);
        var hidden = await AddVariantAsync(vendor, slug, coffee, "DR-OLD", 40);
        await PostAsync(vendor, slug, $"{coffee}/variants/{hidden}/archive");
        var tea = await CreateProductAsync(vendor, slug, "Green Tea");
        var empty = await AddVariantAsync(vendor, slug, tea, "GT-1", 20);
        var archived = await CreateProductAsync(vendor, slug, "Archived product");
        await AddVariantAsync(vendor, slug, archived, "AR-1", 20);
        await PostAsync(vendor, slug, $"{archived}/archive");
        // "low" has more on hand than "full", but most of it is reserved.
        await SetStockAsync(full, 10, 3);
        await SetStockAsync(low, 12, 11);

        var all = await ListStockAsync(vendor, slug);
        var bySku = await ListStockAsync(vendor, slug, "?search=gt-1");
        var byName = await ListStockAsync(vendor, slug, "?search=roast&pageSize=1&page=2");

        Assert.Equal(
            [
                new StockListItem(tea, "Green Tea", empty, "GT-1", "GT-1", 0, 0, 0),
                new StockListItem(coffee, "Dark Roast", low, "DR-LOW", "DR-LOW", 12, 11, 1),
                new StockListItem(coffee, "Dark Roast", full, "DR-FULL", "DR-FULL", 10, 3, 7)
            ],
            all.Items);
        Assert.Equal(3, all.TotalCount);
        Assert.Equal((empty, 1), (Assert.Single(bySku.Items).VariantId, bySku.TotalCount));
        Assert.Equal((full, 2), (Assert.Single(byName.Items).VariantId, byName.TotalCount));
    }

    [Fact]
    public async Task Stock_list_is_private_and_checks_the_page()
    {
        const string url = "/api/stores/stock-list-c/vendor/stock";
        var vendor = await LoginAsVendorAsync("stock-list-c@test.local", "stock-list-c");
        var otherVendor = await LoginAsVendorAsync("stock-list-d@test.local", "stock-list-d");

        AssertProblem(HttpStatusCode.Unauthorized, await Api.CreateClient().GetAsync(url));
        AssertProblem(HttpStatusCode.Forbidden, await otherVendor.GetAsync(url));
        AssertProblem(HttpStatusCode.BadRequest, await vendor.GetAsync($"{url}?page=0"));
        AssertProblem(HttpStatusCode.BadRequest, await vendor.GetAsync($"{url}?pageSize=101"));
    }

    // No endpoint reserves stock yet, so this writes the numbers directly.
    private async Task SetStockAsync(int variantId, int onHand, int reserved)
    {
        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();
        var rows = await db.Database.ExecuteSqlAsync(
            $"UPDATE inventory SET quantity_on_hand = {onHand}, quantity_reserved = {reserved} WHERE product_variant_id = {variantId}");
        Assert.Equal(1, rows);
    }

    private static async Task<PagedResult<StockListItem>> ListStockAsync(HttpClient vendor, string slug, string query = "") =>
        (await vendor.GetFromJsonAsync<PagedResult<StockListItem>>($"/api/stores/{slug}/vendor/stock{query}"))!;

    private static async Task<PagedResult<VendorProductListItem>> ListAsync(HttpClient vendor, string slug, string query = "") =>
        (await vendor.GetFromJsonAsync<PagedResult<VendorProductListItem>>($"/api/stores/{slug}/vendor/products{query}"))!;

    private static async Task<int> AddVariantAsync(HttpClient vendor, string slug, int productId, string sku, decimal unitPrice)
    {
        var response = await vendor.PostAsJsonAsync(
            $"/api/stores/{slug}/vendor/products/{productId}/variants", new { name = sku, sku, unitPrice });
        return (await response.Content.ReadFromJsonAsync<CreatedVariant>())!.Id;
    }

    private static async Task PostAsync(HttpClient vendor, string slug, string path)
    {
        var response = await vendor.PostAsync($"/api/stores/{slug}/vendor/products/{path}", null);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
