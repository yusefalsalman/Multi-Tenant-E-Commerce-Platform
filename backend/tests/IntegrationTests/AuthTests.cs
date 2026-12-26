using System.Net;
using System.Net.Http.Json;
using MultiTenantCommerce.Api.Controllers;

namespace MultiTenantCommerce.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class AuthTests(CommerceApiFactory api) : ApiTestBase(api)
{
    [Fact]
    public async Task Visitor_cannot_read_me()
    {
        var client = Api.CreateClient();

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logged_in_user_can_read_me()
    {
        var client = await LoginAsNewUserAsync("sara@test.local");

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Customer_cannot_create_a_store()
    {
        var client = await LoginAsNewUserAsync("omar@test.local");
        var store = new { name = "Omar Store", slug = "omar-store", currencyCode = "USD" };

        var response = await client.PostAsJsonAsync("/api/platform/stores", store);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Super_admin_can_create_a_store()
    {
        var client = await LoginAsAdminAsync();
        var store = new { name = "Admin Store", slug = "admin-store", currencyCode = "USD" };

        var response = await client.PostAsJsonAsync("/api/platform/stores", store);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_stops_working_after_logout()
    {
        var client = await LoginAsNewUserAsync("lina@test.local");

        var before = await client.PostAsync("/api/auth/refresh", null);
        await client.PostAsync("/api/auth/logout", null);
        var after = await client.PostAsync("/api/auth/refresh", null);

        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task Refresh_token_works_only_once()
    {
        var client = await LoginAsNewUserAsync("noor@test.local");
        var refresh = await client.PostAsync("/api/auth/refresh", null);
        var cookie = refresh.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        var other = Api.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        other.DefaultRequestHeaders.Add("Cookie", cookie);

        var firstUse = await other.PostAsync("/api/auth/refresh", null);
        var secondUse = await other.PostAsync("/api/auth/refresh", null);

        Assert.Equal(HttpStatusCode.OK, firstUse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, secondUse.StatusCode);
    }

    [Fact]
    public async Task Reusing_an_old_refresh_token_ends_the_session()
    {
        var owner = await LoginAsNewUserAsync("huda@test.local");
        var refresh = await owner.PostAsync("/api/auth/refresh", null);
        var stolenCookie = refresh.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        await owner.PostAsync("/api/auth/refresh", null);

        var thief = Api.CreateClient();
        thief.DefaultRequestHeaders.Add("Cookie", stolenCookie);
        var thiefResponse = await thief.PostAsync("/api/auth/refresh", null);
        var ownerResponse = await owner.PostAsync("/api/auth/refresh", null);

        Assert.Equal(HttpStatusCode.Unauthorized, thiefResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, ownerResponse.StatusCode);
    }

    [Fact]
    public async Task Vendor_can_only_enter_their_own_store()
    {
        var admin = await LoginAsAdminAsync();
        var storeA = await CreateStoreAsync(admin, "store-a");
        await CreateStoreAsync(admin, "store-b");

        var sami = await LoginAsNewUserAsync("sami@test.local");
        await admin.PostAsJsonAsync($"/api/platform/stores/{storeA.Id}/vendors", new { email = "sami@test.local" });

        var ownStore = await sami.GetAsync("/api/stores/store-a/vendor-check");
        var otherStore = await sami.GetAsync("/api/stores/store-b/vendor-check");

        Assert.Equal(HttpStatusCode.OK, ownStore.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, otherStore.StatusCode);
    }

    [Fact]
    public async Task Removed_vendor_loses_access_immediately()
    {
        var admin = await LoginAsAdminAsync();
        var store = await CreateStoreAsync(admin, "store-c");
        var rami = await LoginAsNewUserAsync("rami@test.local");
        var me = await rami.GetFromJsonAsync<AuthController.CurrentUserResponse>("/api/auth/me");
        await admin.PostAsJsonAsync($"/api/platform/stores/{store.Id}/vendors", new { email = "rami@test.local" });

        var before = await rami.GetAsync("/api/stores/store-c/vendor-check");
        await admin.DeleteAsync($"/api/platform/stores/{store.Id}/vendors/{me!.Id}");
        var after = await rami.GetAsync("/api/stores/store-c/vendor-check");

        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, after.StatusCode);
    }

    [Fact]
    public async Task Only_vendors_can_enter_a_store()
    {
        var admin = await LoginAsAdminAsync();
        await CreateStoreAsync(admin, "store-d");

        var visitor = await Api.CreateClient().GetAsync("/api/stores/store-d/vendor-check");
        var superAdmin = await admin.GetAsync("/api/stores/store-d/vendor-check");

        Assert.Equal(HttpStatusCode.Unauthorized, visitor.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, superAdmin.StatusCode);
    }
}
