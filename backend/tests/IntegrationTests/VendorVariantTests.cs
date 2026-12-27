using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MultiTenantCommerce.Application.Catalog;
using MultiTenantCommerce.Domain.Catalog;
using MultiTenantCommerce.Infrastructure.Persistence;

namespace MultiTenantCommerce.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class VendorVariantTests(CommerceApiFactory api) : ApiTestBase(api)
{
    [Fact]
    public async Task Vendor_can_add_a_variant_and_publish_the_product()
    {
        var vendor = await LoginAsVendorAsync("amal@test.local", "variant-store-a");
        var productId = await CreateProductAsync(vendor, "variant-store-a", "Dark Roast");
        var url = $"/api/stores/variant-store-a/vendor/products/{productId}";

        var response = await vendor.PostAsJsonAsync($"{url}/variants", new { name = "1 kg bag", sku = " bag-1kg ", unitPrice = 45.5m });
        var variant = await response.Content.ReadFromJsonAsync<CreatedVariant>();
        var publish = await vendor.PostAsync($"{url}/publish", null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(new CreatedVariant(variant!.Id, productId, "1 kg bag", "BAG-1KG", 45.5m), variant);
        Assert.Equal(HttpStatusCode.NoContent, publish.StatusCode);
    }

    [Fact]
    public async Task New_variant_starts_with_zero_stock()
    {
        const string slug = "variant-store-m";
        var vendor = await LoginAsVendorAsync("mona@test.local", slug);
        var productId = await CreateProductAsync(vendor, slug, "Dark Roast");

        var variantId = await ReadIdAsync(await AddVariantAsync(vendor, slug, productId, "BAG"));

        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();
        var stock = await db.Inventory.IgnoreQueryFilters().SingleAsync(stock => stock.ProductVariantId == variantId);

        Assert.Equal((0, 0), (stock.QuantityOnHand, stock.QuantityReserved));
    }

    [Theory]
    [InlineData("", "BAG", 10)]
    [InlineData("Bag", "", 10)]
    [InlineData("Bag", "BAG", 0)]
    [InlineData("Bag", "BAG", -5)]
    [InlineData("Bag", "BAG", 10.1234)]
    public async Task Variant_needs_a_name_sku_and_valid_price(string name, string sku, double unitPrice)
    {
        var slug = $"variant-store-{Guid.NewGuid():N}";
        var vendor = await LoginAsVendorAsync($"{slug}@test.local", slug);
        var productId = await CreateProductAsync(vendor, slug, "Dark Roast");

        var response = await vendor.PostAsJsonAsync($"/api/stores/{slug}/vendor/products/{productId}/variants", new { name, sku, unitPrice });

        AssertProblem(HttpStatusCode.BadRequest, response);
    }

    [Fact]
    public async Task Sku_is_unique_inside_one_store_only()
    {
        var vendor = await LoginAsVendorAsync("basel@test.local", "variant-store-b");
        var otherVendor = await LoginAsVendorAsync("carla@test.local", "variant-store-c");
        var productId = await CreateProductAsync(vendor, "variant-store-b", "Dark Roast");
        var secondProductId = await CreateProductAsync(vendor, "variant-store-b", "Light Roast");
        var otherProductId = await CreateProductAsync(otherVendor, "variant-store-c", "Green Tea");

        var first = await AddVariantAsync(vendor, "variant-store-b", productId, "BAG");
        var sameStore = await AddVariantAsync(vendor, "variant-store-b", secondProductId, "bag");
        var otherStore = await AddVariantAsync(otherVendor, "variant-store-c", otherProductId, "BAG");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        AssertProblem(HttpStatusCode.Conflict, sameStore);
        Assert.Equal(HttpStatusCode.Created, otherStore.StatusCode);
    }

    [Fact]
    public async Task Same_sku_at_the_same_moment_is_saved_once()
    {
        var vendor = await LoginAsVendorAsync("dima@test.local", "variant-store-d");
        var productId = await CreateProductAsync(vendor, "variant-store-d", "Dark Roast");

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => AddVariantAsync(vendor, "variant-store-d", productId, "BAG")));

        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
        Assert.Equal(4, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Variant_needs_an_open_product_in_the_vendors_store()
    {
        var owner = await LoginAsVendorAsync("eyad@test.local", "variant-store-e");
        var otherVendor = await LoginAsVendorAsync("farah@test.local", "variant-store-f");
        var productId = await CreateProductAsync(owner, "variant-store-e", "Dark Roast");

        var otherStore = await AddVariantAsync(otherVendor, "variant-store-f", productId, "BAG");
        await owner.PostAsync($"/api/stores/variant-store-e/vendor/products/{productId}/archive", null);
        var archived = await AddVariantAsync(owner, "variant-store-e", productId, "BAG");

        AssertProblem(HttpStatusCode.NotFound, otherStore);
        AssertProblem(HttpStatusCode.Conflict, archived);
    }

    [Fact]
    public async Task Vendor_can_edit_a_variant()
    {
        const string slug = "variant-store-g";
        var vendor = await LoginAsVendorAsync("ghada@test.local", slug);
        var productId = await CreateProductAsync(vendor, slug, "Dark Roast");
        var variantId = await ReadIdAsync(await AddVariantAsync(vendor, slug, productId, "BAG"));
        await AddVariantAsync(vendor, slug, productId, "BOX");
        var url = VariantUrl(slug, productId, variantId);

        var edited = await vendor.PutAsJsonAsync(url, new { name = "Big bag", sku = "bag", unitPrice = 25.5m });
        var takenSku = await vendor.PutAsJsonAsync(url, new { name = "Box", sku = "box", unitPrice = 30 });
        var noPrice = await vendor.PutAsJsonAsync(url, new { name = "Box", sku = "BAG", unitPrice = 0 });
        var saved = await ReadVariantAsync(variantId);

        Assert.Equal(HttpStatusCode.NoContent, edited.StatusCode);
        AssertProblem(HttpStatusCode.Conflict, takenSku);
        AssertProblem(HttpStatusCode.BadRequest, noPrice);
        Assert.Equal(("Big bag", "BAG", 25.5m), (saved.Name, saved.Sku, saved.UnitPrice));
    }

    [Fact]
    public async Task Variant_is_edited_only_through_its_own_open_product()
    {
        const string slug = "variant-store-h";
        var vendor = await LoginAsVendorAsync("hani@test.local", slug);
        var otherVendor = await LoginAsVendorAsync("iman@test.local", "variant-store-i");
        var productId = await CreateProductAsync(vendor, slug, "Dark Roast");
        var secondProductId = await CreateProductAsync(vendor, slug, "Light Roast");
        var variantId = await ReadIdAsync(await AddVariantAsync(vendor, slug, productId, "BAG"));
        var change = new { name = "Changed", sku = "CHANGED", unitPrice = 99 };

        var otherStore = await otherVendor.PutAsJsonAsync(VariantUrl("variant-store-i", productId, variantId), change);
        var wrongProduct = await vendor.PutAsJsonAsync(VariantUrl(slug, secondProductId, variantId), change);
        await vendor.PostAsync($"/api/stores/{slug}/vendor/products/{productId}/archive", null);
        var archivedProduct = await vendor.PutAsJsonAsync(VariantUrl(slug, productId, variantId), change);

        AssertProblem(HttpStatusCode.NotFound, otherStore);
        AssertProblem(HttpStatusCode.NotFound, wrongProduct);
        AssertProblem(HttpStatusCode.Conflict, archivedProduct);
        Assert.Equal("BAG", (await ReadVariantAsync(variantId)).Sku);
    }

    [Fact]
    public async Task Two_price_edits_at_the_same_moment_cannot_overwrite_each_other()
    {
        const string slug = "variant-store-j";
        var vendor = await LoginAsVendorAsync("jana@test.local", slug);
        var productId = await CreateProductAsync(vendor, slug, "Dark Roast");
        var variantId = await ReadIdAsync(await AddVariantAsync(vendor, slug, productId, "BAG"));

        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();
        await using var firstEdit = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"UPDATE product_variants SET unit_price = 20 WHERE product_variant_id = {variantId}");

        var secondEdit = vendor.PutAsJsonAsync(VariantUrl(slug, productId, variantId), new { name = "Bag", sku = "BAG", unitPrice = 30 });
        await WaitForBlockedSaveAsync(db);
        await firstEdit.CommitAsync();

        AssertProblem(HttpStatusCode.Conflict, await secondEdit);
        Assert.Equal(20, (await ReadVariantAsync(variantId)).UnitPrice);
    }

    [Fact]
    public async Task Archiving_the_last_variant_returns_the_product_to_draft()
    {
        const string slug = "variant-store-k";
        var vendor = await LoginAsVendorAsync("khaled@test.local", slug);
        var (productId, bagId, boxId) = await PublishWithTwoVariantsAsync(vendor, slug);

        var first = await vendor.PostAsync($"{VariantUrl(slug, productId, bagId)}/archive", null);
        var again = await vendor.PostAsync($"{VariantUrl(slug, productId, bagId)}/archive", null);
        var statusWithOneLeft = await ReadProductStatusAsync(productId);
        var editArchived = await vendor.PutAsJsonAsync(VariantUrl(slug, productId, bagId), new { name = "Bag", sku = "BAG", unitPrice = 5 });
        var last = await vendor.PostAsync($"{VariantUrl(slug, productId, boxId)}/archive", null);
        var statusWithNoneLeft = await ReadProductStatusAsync(productId);
        await AddVariantAsync(vendor, slug, productId, "NEW");
        var publishAgain = await vendor.PostAsync($"/api/stores/{slug}/vendor/products/{productId}/publish", null);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        Assert.Equal(ProductStatus.Published, statusWithOneLeft);
        AssertProblem(HttpStatusCode.Conflict, editArchived);
        Assert.Equal(HttpStatusCode.NoContent, last.StatusCode);
        Assert.Equal(ProductStatus.Draft, statusWithNoneLeft);
        Assert.Equal(HttpStatusCode.NoContent, publishAgain.StatusCode);
    }

    [Fact]
    public async Task Last_two_variants_cannot_be_archived_at_the_same_moment()
    {
        const string slug = "variant-store-l";
        var vendor = await LoginAsVendorAsync("layla@test.local", slug);
        var (productId, bagId, boxId) = await PublishWithTwoVariantsAsync(vendor, slug);

        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();
        await using var hold = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM products WHERE product_id = {productId} FOR UPDATE");

        // Both requests read the product before either of them can save.
        var archiveBag = vendor.PostAsync($"{VariantUrl(slug, productId, bagId)}/archive", null);
        var archiveBox = vendor.PostAsync($"{VariantUrl(slug, productId, boxId)}/archive", null);
        await WaitForBlockedSaveAsync(db, requests: 2);
        await hold.CommitAsync();
        var responses = await Task.WhenAll(archiveBag, archiveBox);

        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.NoContent));
        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));

        // Trying again archives the one that was refused.
        await vendor.PostAsync($"{VariantUrl(slug, productId, bagId)}/archive", null);
        await vendor.PostAsync($"{VariantUrl(slug, productId, boxId)}/archive", null);
        Assert.Equal(ProductStatus.Draft, await ReadProductStatusAsync(productId));
    }

    private static async Task<(int ProductId, int BagId, int BoxId)> PublishWithTwoVariantsAsync(HttpClient vendor, string slug)
    {
        var productId = await CreateProductAsync(vendor, slug, "Dark Roast");
        var bagId = await ReadIdAsync(await AddVariantAsync(vendor, slug, productId, "BAG"));
        var boxId = await ReadIdAsync(await AddVariantAsync(vendor, slug, productId, "BOX"));

        var publish = await vendor.PostAsync($"/api/stores/{slug}/vendor/products/{productId}/publish", null);
        Assert.Equal(HttpStatusCode.NoContent, publish.StatusCode);

        return (productId, bagId, boxId);
    }

    private static string VariantUrl(string slug, int productId, int variantId) =>
        $"/api/stores/{slug}/vendor/products/{productId}/variants/{variantId}";

    private static async Task<int> ReadIdAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<CreatedVariant>())!.Id;

    // Reads the database directly, because there is no endpoint that shows a variant yet.
    private async Task<ProductVariant> ReadVariantAsync(int variantId)
    {
        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();

        return await db.ProductVariants.IgnoreQueryFilters().AsNoTracking().SingleAsync(variant => variant.Id == variantId);
    }

    private static Task<HttpResponseMessage> AddVariantAsync(HttpClient vendor, string slug, int productId, string sku) =>
        vendor.PostAsJsonAsync($"/api/stores/{slug}/vendor/products/{productId}/variants", new { name = "Bag", sku, unitPrice = 10 });
}
