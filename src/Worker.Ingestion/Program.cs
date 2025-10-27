using Microsoft.EntityFrameworkCore;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.Services;
using OKX.Cosmos.Worker.Ingestion;
using OKX.Cosmos.Worker.Ingestion.Services;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .WriteTo.Console()
    .WriteTo.File("logs/okx-cosmos-worker-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Services.AddLogging(loggingBuilder => loggingBuilder.AddSerilog());

// Add Entity Framework with dynamic provider
var databaseProvider = builder.Configuration["Database:Provider"]?.ToLower() ?? "sqlite";
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var migrationsAssembly = builder.Configuration["Database:MigrationsAssembly"] ?? "OKX.Cosmos.Api";

builder.Services.AddDbContext<CosmosDbContext>(options =>
{
    switch (databaseProvider)
    {
        case "sqlite":
            options.UseSqlite(connectionString, b => b.MigrationsAssembly(migrationsAssembly));
            break;
        case "sqlserver":
            options.UseSqlServer(connectionString, b => b.MigrationsAssembly(migrationsAssembly));
            break;
        case "postgresql":
            options.UseNpgsql(connectionString, b => b.MigrationsAssembly(migrationsAssembly));
            break;
        default:
            options.UseSqlite(connectionString, b => b.MigrationsAssembly(migrationsAssembly));
            break;
    }
});

// Add HTTP client
builder.Services.AddHttpClient();

// Add OKX services
builder.Services.AddHttpClient<IOKXApiService, OKXApiService>();
builder.Services.AddSingleton<IOKXWebSocketService, OKXWebSocketService>();

// Add the worker service
builder.Services.AddHostedService<Worker>();

var host = builder.Build();

// Ensure database is created
using (var scope = host.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();
    await context.Database.EnsureCreatedAsync();
}

host.Run();
