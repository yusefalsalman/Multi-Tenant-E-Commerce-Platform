using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using MultiTenantCommerce.Api.Auth;
using MultiTenantCommerce.Api.Authorization;
using MultiTenantCommerce.Api.Errors;
using MultiTenantCommerce.Api.OpenApi;
using MultiTenantCommerce.Api.Tenancy;
using MultiTenantCommerce.Application.Accounts;
using MultiTenantCommerce.Application.Behaviors;
using MultiTenantCommerce.Application.Catalog;
using MultiTenantCommerce.Application.Platform;
using MultiTenantCommerce.Application.Tenancy;
using MultiTenantCommerce.Infrastructure.Identity;
using MultiTenantCommerce.Infrastructure.Persistence;
using Npgsql;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog(configuration => configuration
    .ReadFrom.Configuration(builder.Configuration)
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {TraceId} {Message:lj}{NewLine}{Exception}"));

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(allowIntegerValues: false)));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();

builder.Services.AddHealthChecks();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Multi-Tenant Commerce API",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste the access token from POST /api/auth/login."
    });
    options.OperationFilter<BearerTokenFilter>();

    // Without these, every string and list looks like it could be null.
    options.SupportNonNullableReferenceTypes();
    options.NonNullableReferenceTypesAsRequired();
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

// Dapper reads use this. EF Core manages its own connections.
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT issuer is missing.");
var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT audience is missing.");
var encodedSigningKey = builder.Configuration["Jwt:SigningKey"]
    ?? throw new InvalidOperationException("JWT signing key is missing. Set Jwt:SigningKey in configuration.");
var signingKeyBytes = Convert.FromBase64String(encodedSigningKey);
if (signingKeyBytes.Length < 32)
{
    throw new InvalidOperationException("JWT signing key must encode at least 32 bytes.");
}

var signingKey = new SymmetricSecurityKey(signingKeyBytes);
builder.Services.AddSingleton(new JwtAccessTokenIssuer(jwtIssuer, jwtAudience, signingKey));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateLifetime = true,
            RoleClaimType = "role",
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole<int>>()
    .AddSignInManager()
    .AddEntityFrameworkStores<CommerceDbContext>();

builder.Services.AddScoped<IAccountRegistration, IdentityAccountRegistration>();
builder.Services.AddScoped<IAccountSignIn, IdentityAccountSignIn>();
builder.Services.AddScoped<IRefreshSessionService, PostgresRefreshSessionService>();
builder.Services.AddScoped<IUserRoleReader, PostgresUserRoleReader>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

builder.Services.AddScoped<ITenantLookup, PostgresTenantLookup>();
builder.Services.AddScoped<IStoreReader, PostgresStoreReader>();
builder.Services.AddScoped<IStoreAdministration, PostgresStoreAdministration>();
builder.Services.AddScoped<IProductAdministration, PostgresProductAdministration>();
builder.Services.AddScoped<IStockAdministration, PostgresStockAdministration>();
builder.Services.AddScoped<IProductCatalogReader, DapperProductCatalogReader>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateStoreCommand>();
builder.Services.AddMediatR(configuration =>
{
    configuration.RegisterServicesFromAssemblyContaining<CreateStoreCommand>();
    configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
    configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
});
builder.Services.AddScoped<ITenantMembershipReader, PostgresTenantMembershipReader>();
builder.Services.AddScoped<IAuthorizationHandler, VendorStoreAccessHandler>();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(VendorStoreRequirement.PolicyName, policy =>
        policy.RequireAuthenticatedUser()
            .AddRequirements(new VendorStoreRequirement()));

    options.AddPolicy(AuthorizationPolicies.Customer, policy =>
        policy.RequireRole(PlatformRoles.Customer));

    options.AddPolicy(AuthorizationPolicies.SuperAdmin, policy =>
        policy.RequireRole(PlatformRoles.SuperAdmin));
});

// Configure the HTTP request pipeline.
var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseHttpsRedirection();

app.UseRouting();
app.UseMiddleware<TenantResolutionMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.Run();
