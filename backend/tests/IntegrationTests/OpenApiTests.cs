using System.Net.Http.Json;
using System.Text.Json;

namespace MultiTenantCommerce.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class OpenApiTests(CommerceApiFactory api) : ApiTestBase(api)
{
    [Theory]
    [InlineData("/api/auth/login", "post", false)]
    [InlineData("/api/stores/{storeSlug}/products", "get", false)]
    [InlineData("/api/stores/{storeSlug}/products/{productId}", "get", false)]
    [InlineData("/api/auth/me", "get", true)]
    [InlineData("/api/platform/stores", "post", true)]
    [InlineData("/api/stores/{storeSlug}/vendor/products", "get", true)]
    [InlineData("/api/stores/{storeSlug}/vendor/stock", "get", true)]
    public async Task Only_protected_endpoints_ask_for_a_token(string path, string method, bool needsToken)
    {
        var document = await Api.CreateClient().GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");

        var scheme = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        var operation = document.GetProperty("paths").GetProperty(path).GetProperty(method);

        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
        Assert.Equal(needsToken, operation.TryGetProperty("security", out var security));
        if (needsToken)
        {
            Assert.True(security[0].TryGetProperty("Bearer", out _));
        }
    }

    [Theory]
    [InlineData("/api/stores/{storeSlug}/products", "get", "200 400 404")]
    [InlineData("/api/stores/{storeSlug}/products/{productId}", "get", "200 404")]
    [InlineData("/api/stores/{storeSlug}/vendor/stock", "get", "200 400 401 403 404")]
    [InlineData("/api/stores/{storeSlug}/vendor/products", "get", "200 400 401 403 404")]
    [InlineData("/api/stores/{storeSlug}/vendor/products", "post", "201 400 401 403 404")]
    [InlineData("/api/stores/{storeSlug}/vendor/products/{productId}", "put", "204 400 401 403 404 409")]
    [InlineData("/api/stores/{storeSlug}/vendor/products/{productId}/publish", "post", "204 401 403 404 409")]
    [InlineData("/api/stores/{storeSlug}/vendor/products/{productId}/archive", "post", "204 401 403 404 409")]
    [InlineData("/api/stores/{storeSlug}/vendor/products/{productId}/variants", "post", "201 400 401 403 404 409")]
    [InlineData("/api/stores/{storeSlug}/vendor/products/{productId}/variants/{variantId}", "put", "204 400 401 403 404 409")]
    [InlineData("/api/stores/{storeSlug}/vendor/products/{productId}/variants/{variantId}/archive", "post", "204 401 403 404 409")]
    [InlineData("/api/stores/{storeSlug}/vendor/products/{productId}/variants/{variantId}/stock-adjustments", "post", "200 400 401 403 404 409")]
    public async Task Catalog_endpoints_list_their_responses(string path, string method, string expected)
    {
        var document = await Api.CreateClient().GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");

        var responses = document.GetProperty("paths").GetProperty(path).GetProperty(method).GetProperty("responses");
        var codes = responses.EnumerateObject().Select(response => response.Name).Order();

        Assert.Equal(expected, string.Join(' ', codes));
    }

    [Theory]
    [InlineData("ProductListItem", "name", false)]
    [InlineData("ProductListItemPagedResult", "items", false)]
    [InlineData("VendorProductListItem", "lowestPrice", true)]
    public async Task Only_optional_values_can_be_null(string schema, string property, bool nullable)
    {
        var document = await Api.CreateClient().GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");

        var field = document.GetProperty("components").GetProperty("schemas").GetProperty(schema)
            .GetProperty("properties").GetProperty(property);

        Assert.Equal(nullable, field.TryGetProperty("nullable", out var value) && value.GetBoolean());
    }

    [Fact]
    public async Task Customers_never_see_stock_numbers()
    {
        var document = await Api.CreateClient().GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");

        var variant = document.GetProperty("components").GetProperty("schemas").GetProperty("ProductVariantItem");
        var fields = variant.GetProperty("properties").EnumerateObject().Select(field => field.Name);

        Assert.Equal(["id", "name", "price", "inStock"], fields);
    }
}
