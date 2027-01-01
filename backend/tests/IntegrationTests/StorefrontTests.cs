using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MultiTenantCommerce.Application.Catalog;
using MultiTenantCommerce.Infrastructure.Persistence;

namespace MultiTenantCommerce.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class StorefrontTests(CommerceApiFactory api) : ApiTestBase(api)
{
    [Fact]
    public async Task Visitor_sees_only_published_products_from_that_store()
    {
        const string slug = "front-store-a";
        var vendor = await LoginAsVendorAsync("front-a@test.local", slug);
        var otherVendor = await LoginAsVendorAsync("front-b@test.local", "front-store-b");
        var published = await CreateProductWithPricesAsync(vendor, slug, "Dark Roast", 400, 120.5m);
        await PostAsync(vendor, slug, $"{published}/publish");
        await CreateProductWithPricesAsync(vendor, slug, "Draft product", 10);
        var archived = await CreateProductWithPricesAsync(vendor, slug, "Archived product", 10);
        await PostAsync(vendor, slug, $"{archived}/publish");
        await PostAsync(vendor, slug, $"{archived}/archive");
        var otherStore = await CreateProductWithPricesAsync(otherVendor, "front-store-b", "Green Tea", 90);
        await PostAsync(otherVendor, "front-store-b", $"{otherStore}/publish");

        var products = await ListProductsAsync(slug);

        Assert.Equal([new ProductListItem(published, "Dark Roast", 120.5m)], products.Items);
        Assert.Equal((1, 20, 1), (products.Page, products.PageSize, products.TotalCount));
    }

    [Fact]
    public async Task Lowest_price_ignores_archived_variants()
    {
        const string slug = "front-store-c";
        var vendor = await LoginAsVendorAsync("front-c@test.local", slug);
        var productId = await CreateProductWithPricesAsync(vendor, slug, "Dark Roast", 400);
        var cheap = await AddVariantAsync(vendor, slug, productId, "CHEAP", 5);
        await PostAsync(vendor, slug, $"{productId}/publish");
        await PostAsync(vendor, slug, $"{productId}/variants/{cheap}/archive");

        var products = await ListProductsAsync(slug);

        Assert.Equal(400, Assert.Single(products.Items).LowestPrice);
    }

    [Fact]
    public async Task Missing_store_has_no_product_list()
    {
        var response = await Api.CreateClient().GetAsync("/api/stores/no-such-store/products");

        AssertProblem(HttpStatusCode.NotFound, response);
    }

    [Fact]
    public async Task Products_are_split_into_pages_without_repeats()
    {
        const string slug = "front-store-d";
        var vendor = await LoginAsVendorAsync("front-d@test.local", slug);
        var ids = new List<int>();
        foreach (var name in new[] { "Same name", "Same name", "Arabica" })
        {
            var productId = await CreateProductWithPricesAsync(vendor, slug, name, 10, 20);
            await PostAsync(vendor, slug, $"{productId}/publish");
            ids.Add(productId);
        }

        var first = await ListProductsAsync(slug, "?page=1&pageSize=2");
        var second = await ListProductsAsync(slug, "?page=2&pageSize=2");
        var afterLast = await ListProductsAsync(slug, $"?page={int.MaxValue}&pageSize=100");

        Assert.Equal([ids[2], ids[0]], first.Items.Select(product => product.Id));
        Assert.Equal([ids[1]], second.Items.Select(product => product.Id));
        Assert.Empty(afterLast.Items);
        Assert.All([first, second, afterLast], page => Assert.Equal(3, page.TotalCount));
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?pageSize=0")]
    [InlineData("?pageSize=101")]
    [InlineData("?page=abc")]
    [InlineData("?sort=Magic")]
    [InlineData("?sort=99")]
    public async Task Invalid_page_is_refused(string query)
    {
        var slug = $"front-store-{Guid.NewGuid():N}";
        await CreateStoreAsync(await LoginAsAdminAsync(), slug);

        var response = await Api.CreateClient().GetAsync($"/api/stores/{slug}/products{query}");

        AssertProblem(HttpStatusCode.BadRequest, response);
    }

    [Fact]
    public async Task Products_can_be_searched_and_sorted()
    {
        const string slug = "front-store-e";
        var vendor = await LoginAsVendorAsync("front-e@test.local", slug);
        foreach (var (name, price) in new[] { ("Dark Roast", 30m), ("Light Roast", 10m), ("100% Arabica", 20m) })
        {
            var productId = await CreateProductWithPricesAsync(vendor, slug, name, price);
            await PostAsync(vendor, slug, $"{productId}/publish");
        }

        async Task<string[]> NamesAsync(string query) =>
            (await ListProductsAsync(slug, query)).Items.Select(product => product.Name).ToArray();

        Assert.Equal(["Light Roast", "100% Arabica", "Dark Roast"], await NamesAsync("?sort=PriceLow"));
        Assert.Equal(["Dark Roast", "100% Arabica", "Light Roast"], await NamesAsync("?sort=PriceHigh"));
        Assert.Equal(["Dark Roast", "Light Roast"], await NamesAsync("?search=roast"));
        Assert.Equal(["Light Roast", "Dark Roast"], await NamesAsync("?search=ROAST&sort=PriceLow"));
        Assert.Equal(["100% Arabica"], await NamesAsync("?search=%25"));
        Assert.Empty(await NamesAsync("?search=_"));
        Assert.Equal(3, (await NamesAsync("?search=%20")).Length);

        var firstRoast = await ListProductsAsync(slug, "?search=roast&pageSize=1");
        Assert.Equal((1, 2), (firstRoast.Items.Count, firstRoast.TotalCount));
    }

    [Fact]
    public async Task Search_text_is_never_run_as_sql()
    {
        const string slug = "front-store-f";
        var vendor = await LoginAsVendorAsync("front-f@test.local", slug);
        var productId = await CreateProductWithPricesAsync(vendor, slug, "Dark Roast", 10);
        await PostAsync(vendor, slug, $"{productId}/publish");

        var alwaysTrue = await ListProductsAsync(slug, $"?search={Uri.EscapeDataString("x' OR '1'='1")}");
        var changeData = await ListProductsAsync(slug, $"?search={Uri.EscapeDataString("'; UPDATE products SET name = 'Hacked'; --")}");
        var afterwards = await ListProductsAsync(slug);

        Assert.Empty(alwaysTrue.Items);
        Assert.Empty(changeData.Items);
        Assert.Equal("Dark Roast", Assert.Single(afterwards.Items).Name);
    }

    [Fact]
    public async Task Product_details_show_active_variants_without_quantities()
    {
        const string slug = "front-store-g";
        var vendor = await LoginAsVendorAsync("front-g@test.local", slug);
        var productId = await CreateProductAsync(vendor, slug, "Dark Roast");
        var reserved = await AddVariantAsync(vendor, slug, productId, "RESERVED", 50);
        var inStock = await AddVariantAsync(vendor, slug, productId, "IN-STOCK", 20);
        var empty = await AddVariantAsync(vendor, slug, productId, "EMPTY", 30);
        var archived = await AddVariantAsync(vendor, slug, productId, "ARCHIVED", 10);
        await AddStockAsync(vendor, slug, productId, inStock, 5);
        await AddStockAsync(vendor, slug, productId, reserved, 2);
        await ReserveStockAsync(reserved, 2);
        await PostAsync(vendor, slug, $"{productId}/variants/{archived}/archive");
        await PostAsync(vendor, slug, $"{productId}/publish");

        var response = await Api.CreateClient().GetAsync($"/api/stores/{slug}/products/{productId}");
        var product = await response.Content.ReadFromJsonAsync<ProductDetails>();

        Assert.Equal((productId, "Dark Roast"), (product!.Id, product.Name));
        Assert.Equal(
            [
                new ProductVariantItem(inStock, "IN-STOCK", 20, true),
                new ProductVariantItem(empty, "EMPTY", 30, false),
                new ProductVariantItem(reserved, "RESERVED", 50, false)
            ],
            product.Variants);
        Assert.DoesNotContain("quantity", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Hidden_products_look_like_missing_ones()
    {
        const string slug = "front-store-h";
        var vendor = await LoginAsVendorAsync("front-h@test.local", slug);
        var otherVendor = await LoginAsVendorAsync("front-i@test.local", "front-store-i");
        var draft = await CreateProductWithPricesAsync(vendor, slug, "Draft product", 10);
        var archived = await CreateProductWithPricesAsync(vendor, slug, "Archived product", 10);
        await PostAsync(vendor, slug, $"{archived}/publish");
        await PostAsync(vendor, slug, $"{archived}/archive");
        var otherStore = await CreateProductWithPricesAsync(otherVendor, "front-store-i", "Green Tea", 10);
        await PostAsync(otherVendor, "front-store-i", $"{otherStore}/publish");

        foreach (var productId in new[] { draft, archived, otherStore, int.MaxValue })
        {
            var response = await Api.CreateClient().GetAsync($"/api/stores/{slug}/products/{productId}");
            AssertProblem(HttpStatusCode.NotFound, response);
        }
    }

    [Fact]
    public async Task Disabled_store_hides_its_products()
    {
        const string slug = "front-store-j";
        var vendor = await LoginAsVendorAsync("front-j@test.local", slug);
        var productId = await CreateProductWithPricesAsync(vendor, slug, "Dark Roast", 10);
        await PostAsync(vendor, slug, $"{productId}/publish");
        var admin = await LoginAsAdminAsync();
        var storeId = await ReadStoreIdAsync(slug);
        var visitor = Api.CreateClient();
        string[] urls = [$"/api/stores/{slug}/products", $"/api/stores/{slug}/products/{productId}"];

        (await admin.PostAsync($"/api/platform/stores/{storeId}/disable", null)).EnsureSuccessStatusCode();
        foreach (var url in urls)
        {
            AssertProblem(HttpStatusCode.NotFound, await visitor.GetAsync(url));
        }

        (await admin.PostAsync($"/api/platform/stores/{storeId}/enable", null)).EnsureSuccessStatusCode();
        foreach (var url in urls)
        {
            Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync(url)).StatusCode);
        }
    }

    [Fact]
    public async Task Shopper_sees_each_vendor_change()
    {
        const string slug = "front-store-k";
        var vendor = await LoginAsVendorAsync("front-k@test.local", slug);
        var visitor = Api.CreateClient();
        var productId = await CreateProductAsync(vendor, slug, "Dark Roast");
        var variantId = await AddVariantAsync(vendor, slug, productId, "BAG", 10);
        var url = $"/api/stores/{slug}/products/{productId}";

        async Task<bool> InStockAsync() =>
            Assert.Single((await visitor.GetFromJsonAsync<ProductDetails>(url))!.Variants).InStock;

        AssertProblem(HttpStatusCode.NotFound, await visitor.GetAsync(url));

        await PostAsync(vendor, slug, $"{productId}/publish");
        Assert.False(await InStockAsync());

        await AddStockAsync(vendor, slug, productId, variantId, 5);
        Assert.True(await InStockAsync());

        await AddStockAsync(vendor, slug, productId, variantId, -5, "Damaged");
        Assert.False(await InStockAsync());

        // Without a sellable variant the product goes back to Draft.
        await PostAsync(vendor, slug, $"{productId}/variants/{variantId}/archive");
        AssertProblem(HttpStatusCode.NotFound, await visitor.GetAsync(url));
        Assert.Empty((await ListProductsAsync(slug)).Items);
    }

    private async Task<int> ReadStoreIdAsync(string slug)
    {
        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();
        return await db.Tenants.Where(tenant => tenant.Slug == slug).Select(tenant => tenant.Id).SingleAsync();
    }

    private static async Task AddStockAsync(HttpClient vendor, string slug, int productId, int variantId, int quantityChange, string reason = "NewDelivery")
    {
        var response = await vendor.PostAsJsonAsync(
            $"/api/stores/{slug}/vendor/products/{productId}/variants/{variantId}/stock-adjustments",
            new { quantityChange, reason });
        response.EnsureSuccessStatusCode();
    }

    // No endpoint reserves stock yet, so this writes the number directly.
    private async Task ReserveStockAsync(int variantId, int quantity)
    {
        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();
        var rows = await db.Database.ExecuteSqlAsync(
            $"UPDATE inventory SET quantity_reserved = {quantity} WHERE product_variant_id = {variantId}");
        Assert.Equal(1, rows);
    }

    private async Task<PagedResult<ProductListItem>> ListProductsAsync(string slug, string query = "") =>
        (await Api.CreateClient().GetFromJsonAsync<PagedResult<ProductListItem>>($"/api/stores/{slug}/products{query}"))!;

    private static async Task<int> CreateProductWithPricesAsync(HttpClient vendor, string slug, string name, params decimal[] prices)
    {
        var productId = await CreateProductAsync(vendor, slug, name);
        for (var i = 0; i < prices.Length; i++)
        {
            await AddVariantAsync(vendor, slug, productId, $"P{productId}-{i}", prices[i]);
        }

        return productId;
    }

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
