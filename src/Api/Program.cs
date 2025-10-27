using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using NSwag;
using NSwag.Generation.Processors.Security;
using OKX.Cosmos.Api.Middleware;
using OKX.Cosmos.Api.Services;
using OKX.Cosmos.Shared.Configuration;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.Hubs;
using OKX.Cosmos.Shared.Services;
using Serilog;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .WriteTo.Console()
    .WriteTo.File("logs/okx-cosmos-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container.

// Configure Entity Framework with unified database strategy
builder.Services.AddCosmosDatabase(builder.Configuration);

// Add SignalR
builder.Services.AddSignalR();

// Add API controllers
builder.Services.AddControllers();

// Configure JWT Authentication with enhanced security
builder.Services.AddCosmosJwtAuthentication(builder.Configuration);

builder.Services.AddAuthorization();

// Add custom services
builder.Services.AddScoped<IPasswordHashingService, PasswordHashingService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<OKX.Cosmos.Api.Services.IMarketDataService, MarketDataService>();
builder.Services.AddHttpClient<IOKXApiService, OKXApiService>();
builder.Services.AddScoped<IWatchlistService, WatchlistService>();
builder.Services.AddScoped<IPortfolioService, PortfolioService>();
builder.Services.AddScoped<IAlertService, AlertService>();

// Add hosted services
builder.Services.AddHostedService<OKX.Cosmos.Api.Services.AlertScannerHostedService>();
builder.Services.AddHostedService<RefreshTokenCleanupService>();

// Add memory cache
builder.Services.AddMemoryCache();

// Add NSwag for API documentation and TypeScript client generation
builder.Services.AddCosmosOpenApi();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowNextJS", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:3001")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Add health checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<CosmosDbContext>()
    .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());

var app = builder.Build();

// Apply database migrations if enabled
await app.Services.ApplyDatabaseMigrationsAsync();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseOpenApi();
    app.UseSwaggerUi();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Temporarily disable HTTPS redirect for development
// app.UseHttpsRedirection();

// Add security headers middleware
app.UseMiddleware<SecurityHeadersMiddleware>();

// Use CORS
app.UseCors("AllowNextJS");

// Use Authentication and Authorization
app.UseAuthentication();
app.UseAuthorization();

// Map API controllers
app.MapControllers();

// Map SignalR hub
app.MapHub<MarketDataHub>("/hubs/marketdata");

// Map health checks
app.MapHealthChecks("/health");

app.Run();

// Make Program class accessible for testing
public partial class Program { }
