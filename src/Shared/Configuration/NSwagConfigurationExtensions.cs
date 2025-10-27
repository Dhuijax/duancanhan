using Microsoft.Extensions.DependencyInjection;
using NSwag;
using NSwag.Generation.Processors.Security;

namespace OKX.Cosmos.Shared.Configuration;

public static class NSwagConfigurationExtensions
{
    /// <summary>
    /// Configure NSwag for API documentation and TypeScript client generation
    /// </summary>
    public static IServiceCollection AddCosmosOpenApi(this IServiceCollection services)
    {
        services.AddOpenApiDocument(config =>
        {
            // Basic API information
            config.Title = "OKX Cosmos API";
            config.Version = "v1";
            config.Description = "OKX Cosmos Trading Platform API";

            // Security scheme for JWT
            config.AddSecurity("Bearer", Enumerable.Empty<string>(), new OpenApiSecurityScheme
            {
                Type = OpenApiSecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Enter your JWT token in the format: Bearer {your_token}"
            });

            // Add security processor
            config.OperationProcessors.Add(new AspNetCoreOperationSecurityScopeProcessor("Bearer"));
        });

        return services;
    }

    /// <summary>
    /// Configure TypeScript client generation settings
    /// </summary>
    public static void ConfigureTypeScriptClientGeneration(string outputPath = "../nextjs-frontend/src/lib/api-client.ts")
    {
        // This would typically be configured in a separate build process or MSBuild target
        // For now, we'll document the recommended NSwag configuration
    }
}