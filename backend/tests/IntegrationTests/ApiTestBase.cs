using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MultiTenantCommerce.Api.Auth;
using MultiTenantCommerce.Application.Accounts;
using MultiTenantCommerce.Application.Catalog;
using MultiTenantCommerce.Application.Platform;
using MultiTenantCommerce.Domain.Catalog;
using MultiTenantCommerce.Infrastructure.Identity;
using MultiTenantCommerce.Infrastructure.Persistence;

namespace MultiTenantCommerce.IntegrationTests;

// Helpers shared by the test classes.
public abstract class ApiTestBase(CommerceApiFactory api)
{
    protected CommerceApiFactory Api { get; } = api;

    protected async Task<HttpClient> LoginAsAdminAsync()
    {
        await LoginAsNewUserAsync("admin@test.local");
        await MakeSuperAdminAsync("admin@test.local");
        return await LoginAsNewUserAsync("admin@test.local");
    }

    protected static async Task<CreatedStore> CreateStoreAsync(HttpClient admin, string slug)
    {
        var response = await admin.PostAsJsonAsync("/api/platform/stores", new { name = slug, slug, currencyCode = "USD" });
        return (await response.Content.ReadFromJsonAsync<CreatedStore>())!;
    }

    protected async Task<HttpClient> LoginAsNewUserAsync(string email)
    {
        var client = Api.CreateClient();
        var account = new { displayName = "Test user", email, password = "Passw0rd!" };

        await client.PostAsJsonAsync("/api/auth/register", account);
        var login = await client.PostAsJsonAsync("/api/auth/login", account);
        var token = await login.Content.ReadFromJsonAsync<AccessTokenResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);

        return client;
    }

    protected async Task MakeSuperAdminAsync(string email)
    {
        using var scope = Api.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = await users.FindByEmailAsync(email);
        await users.AddToRoleAsync(user!, PlatformRoles.SuperAdmin);
    }

    protected async Task<HttpClient> LoginAsVendorAsync(string email, string slug)
    {
        var admin = await LoginAsAdminAsync();
        var store = await CreateStoreAsync(admin, slug);
        var vendor = await LoginAsNewUserAsync(email);

        var assigned = await admin.PostAsJsonAsync($"/api/platform/stores/{store.Id}/vendors", new { email });
        Assert.Equal(HttpStatusCode.Created, assigned.StatusCode);

        return vendor;
    }

    protected static void AssertProblem(HttpStatusCode expected, HttpResponseMessage response)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    protected static async Task<int> CreateProductAsync(HttpClient vendor, string slug, string name)
    {
        var response = await vendor.PostAsJsonAsync($"/api/stores/{slug}/vendor/products", new { name });
        return (await response.Content.ReadFromJsonAsync<CreatedProduct>())!.Id;
    }

    // Waits until other requests are stuck behind this test's open transaction.
    protected static async Task WaitForBlockedSaveAsync(CommerceDbContext db, int requests = 1)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var blocked = await db.Database
                .SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM pg_locks WHERE NOT granted")
                .SingleAsync();

            if (blocked >= requests)
            {
                return;
            }

            await Task.Delay(50);
        }

        Assert.Fail("No request reached its save.");
    }

    protected async Task<ProductStatus> ReadProductStatusAsync(int productId)
    {
        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommerceDbContext>();

        return await db.Products.IgnoreQueryFilters()
            .Where(product => product.Id == productId)
            .Select(product => product.Status)
            .SingleAsync();
    }
}
