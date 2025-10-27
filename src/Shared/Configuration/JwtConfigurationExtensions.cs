using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace OKX.Cosmos.Shared.Configuration;

public static class JwtConfigurationExtensions
{
    /// <summary>
    /// Configure JWT authentication with enhanced security settings
    /// </summary>
    public static IServiceCollection AddCosmosJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        // Validate JWT settings
        ValidateJwtSettings(jwtSettings);

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            ConfigureJwtBearerOptions(options, jwtSettings);
        });

        return services;
    }

    /// <summary>
    /// Validate JWT settings for security compliance
    /// </summary>
    private static void ValidateJwtSettings(JwtSettings jwtSettings)
    {
        if (string.IsNullOrEmpty(jwtSettings.SecretKey))
        {
            throw new InvalidOperationException("JWT SecretKey is required");
        }

        if (jwtSettings.SecretKey.Length < 32)
        {
            throw new InvalidOperationException("JWT SecretKey must be at least 32 characters long for security");
        }

        if (string.IsNullOrEmpty(jwtSettings.Issuer))
        {
            throw new InvalidOperationException("JWT Issuer is required");
        }

        if (string.IsNullOrEmpty(jwtSettings.Audience))
        {
            throw new InvalidOperationException("JWT Audience is required");
        }

        if (jwtSettings.AccessTokenExpirationMinutes <= 0)
        {
            throw new InvalidOperationException("Access token expiration must be greater than 0");
        }

        if (jwtSettings.RefreshTokenExpirationDays <= 0)
        {
            throw new InvalidOperationException("Refresh token expiration must be greater than 0");
        }
    }

    /// <summary>
    /// Configure JWT Bearer options with security best practices
    /// </summary>
    private static void ConfigureJwtBearerOptions(JwtBearerOptions options, JwtSettings jwtSettings)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey));

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = jwtSettings.ValidateIssuer,
            ValidateAudience = jwtSettings.ValidateAudience,
            ValidateLifetime = jwtSettings.ValidateLifetime,
            ValidateIssuerSigningKey = jwtSettings.ValidateIssuerSigningKey,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = key,
            ClockSkew = TimeSpan.FromSeconds(jwtSettings.ClockSkewSeconds),
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            RequireAudience = jwtSettings.ValidateAudience,
            SaveSigninToken = jwtSettings.SaveToken
        };

        options.RequireHttpsMetadata = jwtSettings.RequireHttpsMetadata;
        options.SaveToken = jwtSettings.SaveToken;
        options.IncludeErrorDetails = jwtSettings.IncludeErrorDetails;

        // Configure SignalR authentication
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                
                return Task.CompletedTask;
            },
            OnAuthenticationFailed = context =>
            {
                if (jwtSettings.IncludeErrorDetails)
                {
                    context.Response.Headers["Token-Expired"] = "true";
                }
                return Task.CompletedTask;
            },
            OnChallenge = context =>
            {
                if (jwtSettings.IncludeErrorDetails)
                {
                    context.HandleResponse();
                    context.Response.StatusCode = 401;
                    context.Response.ContentType = "application/json";
                    
                    var result = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        error = "unauthorized",
                        message = "Invalid or expired token"
                    });
                    
                    return context.Response.WriteAsync(result);
                }
                
                return Task.CompletedTask;
            }
        };
    }

    /// <summary>
    /// Get JWT security key from configuration
    /// </summary>
    public static SymmetricSecurityKey GetSecurityKey(IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
        
        if (string.IsNullOrEmpty(jwtSettings.SecretKey))
        {
            throw new InvalidOperationException("JWT SecretKey not configured");
        }

        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey));
    }

    /// <summary>
    /// Get signing credentials from configuration
    /// </summary>
    public static SigningCredentials GetSigningCredentials(IConfiguration configuration)
    {
        var key = GetSecurityKey(configuration);
        return new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    }
}