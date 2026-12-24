using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MultiTenantCommerce.Infrastructure.Persistence;
using Npgsql;

namespace MultiTenantCommerce.IntegrationTests;

public sealed class CommerceApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string TestDatabase = "commerce_tests";

    // The refresh cookie is Secure, so clients only send it over HTTPS.
    public CommerceApiFactory() => ClientOptions.BaseAddress = new Uri("https://localhost");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<Program>()
            .AddEnvironmentVariables()
            .Build();

        // Same server and login as development, but a different database.
        var connection = new NpgsqlConnectionStringBuilder(configuration.GetConnectionString("Commerce"))
        {
            Database = TestDatabase
        };

        builder.UseSetting("ConnectionStrings:Commerce", connection.ConnectionString);

        builder.ConfigureServices(services =>
            services.AddControllers().AddApplicationPart(typeof(VendorCheckController).Assembly));
    }

    public async Task InitializeAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<CommerceDbContext>().Database;

        if (database.GetDbConnection().Database != TestDatabase)
        {
            throw new InvalidOperationException("The tests must not run against the development database.");
        }

        await database.EnsureDeletedAsync();
        await database.MigrateAsync();
    }

    Task IAsyncLifetime.DisposeAsync() => base.DisposeAsync().AsTask();
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<CommerceApiFactory>
{
    public const string Name = "Api";
}
