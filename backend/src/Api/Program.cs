using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using MultiTenantCommerce.Api.Tenancy;
using MultiTenantCommerce.Application.Tenancy;
using MultiTenantCommerce.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

builder.Services.AddHealthChecks();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Multi-Tenant Commerce API",
        Version = "v1"
    });
});

builder.Services.AddScoped<TenantContext>();
builder.Services.AddScoped<ICurrentTenant>(services => services.GetRequiredService<TenantContext>());

var connectionString = builder.Configuration.GetConnectionString("Commerce")
    ?? throw new InvalidOperationException(
        "Connection string 'Commerce' is missing.");

builder.Services.AddScoped<InventoryAuditInterceptor>();

builder.Services.AddDbContext<CommerceDbContext>((services, options) =>
    options.UseNpgsql(connectionString)
        .AddInterceptors(services.GetRequiredService<InventoryAuditInterceptor>()));

builder.Services.AddScoped<ITenantLookup, PostgresTenantLookup>();
builder.Services.AddScoped<IStoreReader, PostgresStoreReader>();

// Configure the HTTP request pipeline.
var app = builder.Build();

app.UseHttpsRedirection();

app.UseRouting();
app.UseMiddleware<TenantResolutionMiddleware>();

app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.Run();
