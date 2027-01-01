using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MultiTenantCommerce.Api.Controllers;
using MultiTenantCommerce.Application.Catalog;
using MultiTenantCommerce.Domain.Catalog;
using MultiTenantCommerce.Infrastructure.Persistence;

namespace MultiTenantCommerce.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class VendorStockTests(CommerceApiFactory api) : ApiTestBase(api)
{
    [Fact]
    public async Task Stock_changes_are_saved_with_who_and_why()
    {
        const string slug = "stock-store-a";
        var vendor = await LoginAsVendorAsync("stock-a@test.local", slug);
        var me = await vendor.GetFromJsonAsync<AuthController.CurrentUserResponse>("/api/auth/me");
        var (productId, variantId) = await CreateVariantAsync(vendor, slug);

        await AdjustAsync(vendor, slug, productId, variantId, 20, "NewDelivery");
        var response = await AdjustAsync(vendor, slug, productId, variantId, -5, "Damaged");
        var stock = await response.Content.ReadFromJsonAsync<StockLevel>();
        var movements = await ReadMovementsAsync(variantId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new StockLevel(variantId, OnHand: 15, Reserved: 0, Available: 15), stock);
        Assert.Equal(
            [(20, StockChangeReason.NewDelivery, me!.Id), (-5, StockChangeReason.Damaged, me.Id)],
            movements.Select(movement => (movement.QuantityChange, movement.Reason, movement.ChangedBy!.Value)));
    }

    [Fact]
    public async Task Reserved_stock_cannot_be_removed()
    {
        const string slug = "stock-store-b";
        var vendor = await LoginAsVendorAsync("stock-b@test.local", slug);
        var (productId, variantId) = await CreateVariantAsync(vendor, slug);
        await AdjustAsync(vendor, slug, productId, variantId, 10, "NewDelivery");
        await ReserveAsync(variantId, 3);

        var tooMany = await AdjustAsync(vendor, slug, productId, variantId, -8, "Lost");
        var movementsAfterRefusal = await ReadMovementsAsync(variantId);
        var allAvailable = await AdjustAsync(vendor, slug, productId, variantId, -7, "Lost");
        var stock = await allAvailable.Content.ReadFromJsonAsync<StockLevel>();

        AssertProblem(HttpStatusCode.Conflict, tooMany);
        Assert.Single(movementsAfterRefusal);
        Assert.Equal(new StockLevel(variantId, OnHand: 3, Reserved: 3, Available: 0), stock);
    }

    [Fact]
    public async Task Stock_change_needs_an_amount_and_a_matching_reason()
    {
        const string slug = "stock-store-c";
        var vendor = await LoginAsVendorAsync("stock-c@test.local", slug);
        var (productId, variantId) = await CreateVariantAsync(vendor, slug);
        object[] invalidRequests =
        [
            new { quantityChange = 0, reason = "CountCorrection" },
            new { quantityChange = 1_000_001, reason = "NewDelivery" },
            new { quantityChange = -5, reason = "NewDelivery" },
            new { quantityChange = 5, reason = "Damaged" },
            new { quantityChange = 5, reason = "Magic" },
            new { quantityChange = 5, reason = 0 },
            new { quantityChange = 5 }
        ];

        foreach (var request in invalidRequests)
        {
            var response = await vendor.PostAsJsonAsync(StockUrl(slug, productId, variantId), request);
            AssertProblem(HttpStatusCode.BadRequest, response);
        }

        Assert.Empty(await ReadMovementsAsync(variantId));
    }

    [Fact]
    public async Task Stock_changes_only_for_the_vendors_own_open_variant()
    {
        const string slug = "stock-store-d";
        var vendor = await LoginAsVendorAsync("stock-d@test.local", slug);
        var otherVendor = await LoginAsVendorAsync("stock-e@test.local", "stock-store-e");
        var (productId, variantId) = await CreateVariantAsync(vendor, slug);

        var otherStore = await AdjustAsync(otherVendor, "stock-store-e", productId, variantId, 5, "NewDelivery");
        await vendor.PostAsync($"/api/stores/{slug}/vendor/products/{productId}/variants/{variantId}/archive", null);
        var archived = await AdjustAsync(vendor, slug, productId, variantId, 5, "NewDelivery");

        AssertProblem(HttpStatusCode.NotFound, otherStore);
        AssertProblem(HttpStatusCode.Conflict, archived);
        Assert.Empty(await ReadMovementsAsync(variantId));
    }

    [Fact]
    public async Task Two_stock_changes_at_the_same_moment_both_count()
    {
        const string slug = "stock-store-f";
        var vendor = await LoginAsVendorAsync("stock-f@test.local", slug);
        var (productId, variantId) = await CreateVariantAsync(vendor, slug);
        await AdjustAsync(vendor, slug, productId, variantId, 10, "NewDelivery");

        var responses = await AtTheSameMomentAsync(
            variantId,
            () => AdjustAsync(vendor, slug, productId, variantId, 20, "NewDelivery"),
            () => AdjustAsync(vendor, slug, productId, variantId, -2, "Damaged"));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Equal(28, await ReadOnHandAsync(variantId));
        Assert.Equal([-2, 10, 20], (await ReadMovementsAsync(variantId)).Select(movement => movement.QuantityChange).Order());
    }

    [Fact]
    public async Task Two_removals_at_the_same_moment_cannot_take_the_same_stock()
    {
        const string slug = "stock-store-g";
        var vendor = await LoginAsVendorAsync("stock-g@test.local", slug);
        var (productId, variantId) = await CreateVariantAsync(vendor, slug);
        await AdjustAsync(vendor, slug, productId, variantId, 10, "NewDelivery");

        var responses = await AtTheSameMomentAsync(
            variantId,
            () => AdjustAsync(vendor, slug, productId, variantId, -7, "Lost"),
            () => AdjustAsync(vendor, slug, productId, variantId, -7, "Lost"));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        var refused = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        Assert.Contains("enough available stock", await refused.Content.ReadAsStringAsync());
        Assert.Equal(3, await ReadOnHandAsync(variantId));
        Assert.Equal(2, (await ReadMovementsAsync(variantId)).Count);
    }

    [Fact]
    public async Task Stock_change_that_keeps_colliding_is_refused()
    {
        const string slug = "stock-store-h";
        var vendor = await LoginAsVendorAsync("stock-h@test.local", slug);
        var (productId, variantId) = await CreateVariantAsync(vendor, slug);
        await AdjustAsync(vendor, slug, productId, variantId, 10, "NewDelivery");

        await BlockStockUpdatesAsync(variantId);
        HttpResponseMessage refused;
        try
        {
            refused = await AdjustAsync(vendor, slug, productId, variantId, 5, "NewDelivery");
        }
        finally
        {
            await AllowStockUpdatesAsync();
        }

        AssertProblem(HttpStatusCode.Conflict, refused);
        Assert.Contains("changing right now", await refused.Content.ReadAsStringAsync());
        Assert.Equal(10, await ReadOnHandAsync(variantId));
        Assert.Single(await ReadMovementsAsync(variantId));

        var later = await AdjustAsync(vendor, slug, productId, variantId, 5, "NewDelivery");
        Assert.Equal(HttpStatusCode.OK, later.StatusCode);
        Assert.Equal(15, await ReadOnHandAsync(variantId));
    }

    // Makes every update of this stock row change 0 rows, which is what EF Core sees
    // when another request always saves first.
    private Task BlockStockUpdatesAsync(int variantId) => RunSqlAsync($"""
        CREATE FUNCTION skip_stock_update() RETURNS trigger LANGUAGE plpgsql AS 'BEGIN RETURN NULL; END';
        CREATE TRIGGER skip_stock_update BEFORE UPDATE ON inventory
            FOR EACH ROW WHEN (OLD.product_variant_id = {variantId}) EXECUTE FUNCTION skip_stock_update();
        """);

    private Task AllowStockUpdatesAsync() => RunSqlAsync("DROP FUNCTION IF EXISTS skip_stock_update CASCADE;");

    // A trigger can't take SQL parameters. The only value put in the text is an int from the test.
    private async Task RunSqlAsync(string sql)
    {
        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();
#pragma warning disable EF1002
        await db.Database.ExecuteSqlRawAsync(sql);
#pragma warning restore EF1002
    }

    // Locks the stock row until both requests have read it, so they always collide.
    private async Task<HttpResponseMessage[]> AtTheSameMomentAsync(int variantId, params Func<Task<HttpResponseMessage>>[] requests)
    {
        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();
        await using var hold = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM inventory WHERE product_variant_id = {variantId} FOR UPDATE");

        var running = requests.Select(request => request()).ToArray();
        await WaitForBlockedSaveAsync(db, running.Length);
        await hold.CommitAsync();

        return await Task.WhenAll(running);
    }

    private async Task<int> ReadOnHandAsync(int variantId)
    {
        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();

        return await db.Inventory.IgnoreQueryFilters()
            .Where(stock => stock.ProductVariantId == variantId)
            .Select(stock => stock.QuantityOnHand)
            .SingleAsync();
    }

    private static string StockUrl(string slug, int productId, int variantId) =>
        $"/api/stores/{slug}/vendor/products/{productId}/variants/{variantId}/stock-adjustments";

    private static Task<HttpResponseMessage> AdjustAsync(
        HttpClient vendor, string slug, int productId, int variantId, int quantityChange, string reason) =>
        vendor.PostAsJsonAsync(StockUrl(slug, productId, variantId), new { quantityChange, reason });

    private static async Task<(int ProductId, int VariantId)> CreateVariantAsync(HttpClient vendor, string slug)
    {
        var productId = await CreateProductAsync(vendor, slug, "Dark Roast");
        var response = await vendor.PostAsJsonAsync(
            $"/api/stores/{slug}/vendor/products/{productId}/variants", new { name = "Bag", sku = "BAG", unitPrice = 10 });

        return (productId, (await response.Content.ReadFromJsonAsync<CreatedVariant>())!.Id);
    }

    // Writes the database directly, because only orders will reserve stock.
    private async Task ReserveAsync(int variantId, int quantity)
    {
        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();
        await db.Database.ExecuteSqlAsync(
            $"UPDATE inventory SET quantity_reserved = {quantity} WHERE product_variant_id = {variantId}");
    }

    private async Task<List<StockMovement>> ReadMovementsAsync(int variantId)
    {
        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();

        return await db.StockMovements.IgnoreQueryFilters().AsNoTracking()
            .Where(movement => movement.ProductVariantId == variantId)
            .OrderBy(movement => movement.Id)
            .ToListAsync();
    }
}
