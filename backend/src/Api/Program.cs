using Microsoft.OpenApi;
using MultiTenantCommerce.Api.Tenancy;
using MultiTenantCommerce.Application.Tenancy;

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

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<ITenantLookup, DevelopmentTenantLookup>();
}

// Configure the HTTP request pipeline.
var app = builder.Build();

app.UseHttpsRedirection();
app.UseRouting();

if (app.Environment.IsDevelopment())
{
    app.UseMiddleware<TenantResolutionMiddleware>();
}

app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.Run();
