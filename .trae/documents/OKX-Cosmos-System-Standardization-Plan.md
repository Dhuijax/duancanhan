# OKX Cosmos - Kế hoạch Chuẩn hóa và Ổn định Hệ thống

## 1. Tổng quan Dự án

Tài liệu này mô tả kế hoạch chi tiết để chuẩn hóa và ổn định hệ thống OKX Cosmos, giải quyết các vấn đề về tính nhất quán trong database, authentication, API contracts và testing. Mục tiêu là tạo ra một nền tảng ổn định trước khi phát triển các tính năng mới.

## 2. Phân tích Hiện trạng

### 2.1 Vấn đề Database
- **API Project**: Sử dụng SQLite (`okx-cosmos.db`)
- **Worker Project**: Sử dụng SQL Server LocalDB (`(localdb)\\mssqllocaldb`)
- **Hậu quả**: Không đồng bộ dữ liệu, khó khăn trong deployment và maintenance

### 2.2 Vấn đề Authentication & JWT
- **Cấu hình không nhất quán**: JWT settings có thể khác nhau giữa các projects
- **Password hashing**: Chưa sử dụng hashing chuẩn (BCrypt)
- **Refresh token**: Thiếu chính sách revocation và expiration management

### 2.3 Vấn đề API Contracts
- **Manual type definitions**: Frontend định nghĩa types thủ công
- **Potential mismatches**: Có thể không khớp với backend DTOs
- **Maintenance overhead**: Khó đồng bộ khi API thay đổi

### 2.4 Vấn đề Testing
- **Thiếu integration tests**: Không có tests cho các flow quan trọng
- **Risk of regressions**: Khó phát hiện lỗi khi thay đổi code

## 3. Kế hoạch Thực hiện Chi tiết

### 3.1 Nhiệm vụ 1: Hợp nhất Chiến lược Database

#### 3.1.1 Mục tiêu
- Development: SQLite cho tất cả projects
- Production: SQL Server/PostgreSQL
- Đồng bộ connection strings và migrations

#### 3.1.2 Thực hiện

**Bước 1: Cập nhật Connection Strings**

*API Project - appsettings.json*
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=okx-cosmos.db",
    "ProductionConnection": "Server=localhost;Database=OKXCosmos;Trusted_Connection=true;MultipleActiveResultSets=true"
  },
  "Database": {
    "Provider": "SQLite", // SQLite, SqlServer, PostgreSQL
    "MigrationsAssembly": "OKX.Cosmos.Api"
  }
}
```

*Worker Project - appsettings.json*
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=okx-cosmos.db",
    "ProductionConnection": "Server=localhost;Database=OKXCosmos;Trusted_Connection=true;MultipleActiveResultSets=true"
  },
  "Database": {
    "Provider": "SQLite",
    "MigrationsAssembly": "OKX.Cosmos.Api"
  }
}
```

**Bước 2: Cập nhật DbContext Configuration**

*Shared/Data/CosmosDbContext.cs*
```csharp
public class CosmosDbContext : DbContext
{
    private readonly IConfiguration _configuration;
    
    public CosmosDbContext(DbContextOptions<CosmosDbContext> options, IConfiguration configuration) 
        : base(options)
    {
        _configuration = configuration;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var provider = _configuration["Database:Provider"];
            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            
            switch (provider?.ToLower())
            {
                case "sqlite":
                    optionsBuilder.UseSqlite(connectionString);
                    break;
                case "sqlserver":
                    optionsBuilder.UseSqlServer(connectionString);
                    break;
                case "postgresql":
                    optionsBuilder.UseNpgsql(connectionString);
                    break;
                default:
                    optionsBuilder.UseSqlite(connectionString);
                    break;
            }
        }
    }
}
```

**Bước 3: Cập nhật Program.cs cho cả API và Worker**

*API/Program.cs*
```csharp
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
```

### 3.2 Nhiệm vụ 2: Chuẩn hóa JWT & Authentication

#### 3.2.1 Mục tiêu
- Đồng bộ JWT configuration
- Implement BCrypt password hashing
- Thêm refresh token policies

#### 3.2.2 Thực hiện

**Bước 1: Cập nhật JwtSettings**

*Shared/Configuration/JwtSettings.cs*
```csharp
namespace OKX.Cosmos.Shared.Configuration;

public class JwtSettings
{
    public const string SectionName = "JwtSettings";
    
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int AccessTokenExpirationMinutes { get; set; } = 15;
    public int RefreshTokenExpirationDays { get; set; } = 7;
    public int MaxRefreshTokensPerUser { get; set; } = 5;
    public bool RevokeRefreshTokenOnUse { get; set; } = true;
    public int ClockSkewMinutes { get; set; } = 5;
}
```

**Bước 2: Implement Password Hashing Service**

*Shared/Services/IPasswordHashingService.cs*
```csharp
namespace OKX.Cosmos.Shared.Services;

public interface IPasswordHashingService
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string hashedPassword);
}
```

*Shared/Services/PasswordHashingService.cs*
```csharp
using BCrypt.Net;

namespace OKX.Cosmos.Shared.Services;

public class PasswordHashingService : IPasswordHashingService
{
    public string HashPassword(string password)
    {
        return BCrypt.HashPassword(password, BCrypt.GenerateSalt(12));
    }

    public bool VerifyPassword(string password, string hashedPassword)
    {
        return BCrypt.Verify(password, hashedPassword);
    }
}
```

**Bước 3: Cập nhật User Model**

*Shared/Models/User.cs*
```csharp
public class User
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty; // Changed from Password
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public bool IsEmailVerified { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public bool IsActive { get; set; } = true;
    
    // Navigation properties
    public virtual ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public virtual ICollection<Watchlist> Watchlists { get; set; } = new List<Watchlist>();
    public virtual ICollection<Portfolio> Portfolios { get; set; } = new List<Portfolio>();
    public virtual ICollection<Alert> Alerts { get; set; } = new List<Alert>();
}
```

**Bước 4: Thêm RefreshToken Model**

*Shared/Models/RefreshToken.cs*
```csharp
namespace OKX.Cosmos.Shared.Models;

public class RefreshToken
{
    public int RefreshTokenId { get; set; }
    public string Token { get; set; } = string.Empty;
    public int UserId { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevokedByIp { get; set; }
    public string? ReplacedByToken { get; set; }
    public string CreatedByIp { get; set; } = string.Empty;
    
    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsRevoked => RevokedAt != null;
    public bool IsActive => !IsRevoked && !IsExpired;
    
    // Navigation property
    public virtual User User { get; set; } = null!;
}
```

**Bước 5: Cập nhật AuthService**

*API/Services/AuthService.cs*
```csharp
public class AuthService : IAuthService
{
    private readonly CosmosDbContext _context;
    private readonly IJwtService _jwtService;
    private readonly IPasswordHashingService _passwordHashingService;
    private readonly IOptions<JwtSettings> _jwtSettings;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        CosmosDbContext context,
        IJwtService jwtService,
        IPasswordHashingService passwordHashingService,
        IOptions<JwtSettings> jwtSettings,
        ILogger<AuthService> logger)
    {
        _context = context;
        _jwtService = jwtService;
        _passwordHashingService = passwordHashingService;
        _jwtSettings = jwtSettings;
        _logger = logger;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        // Check if user exists
        if (await _context.Users.AnyAsync(u => u.Email == request.Email || u.Username == request.Username))
        {
            throw new InvalidOperationException("User already exists");
        }

        // Create new user with hashed password
        var user = new User
        {
            Username = request.Username,
            Email = request.Email,
            PasswordHash = _passwordHashingService.HashPassword(request.Password),
            FirstName = request.FirstName,
            LastName = request.LastName,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Generate tokens
        var accessToken = _jwtService.GenerateAccessToken(user);
        var refreshToken = await GenerateRefreshTokenAsync(user.UserId, "registration");

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken.Token,
            ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.Value.AccessTokenExpirationMinutes),
            User = MapToUserDto(user)
        };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == request.UsernameOrEmail || u.Username == request.UsernameOrEmail);

        if (user == null || !_passwordHashingService.VerifyPassword(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid credentials");
        }

        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("Account is deactivated");
        }

        // Update last login
        user.LastLoginAt = DateTime.UtcNow;

        // Clean up old refresh tokens
        await CleanupExpiredRefreshTokensAsync(user.UserId);

        // Generate new tokens
        var accessToken = _jwtService.GenerateAccessToken(user);
        var refreshToken = await GenerateRefreshTokenAsync(user.UserId, "login");

        await _context.SaveChangesAsync();

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken.Token,
            ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.Value.AccessTokenExpirationMinutes),
            User = MapToUserDto(user)
        };
    }

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken)
    {
        var token = await _context.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken);

        if (token == null || !token.IsActive)
        {
            throw new UnauthorizedAccessException("Invalid refresh token");
        }

        // Revoke old token if configured
        if (_jwtSettings.Value.RevokeRefreshTokenOnUse)
        {
            token.RevokedAt = DateTime.UtcNow;
        }

        // Generate new tokens
        var accessToken = _jwtService.GenerateAccessToken(token.User);
        var newRefreshToken = await GenerateRefreshTokenAsync(token.UserId, "refresh");

        if (_jwtSettings.Value.RevokeRefreshTokenOnUse)
        {
            token.ReplacedByToken = newRefreshToken.Token;
        }

        await _context.SaveChangesAsync();

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = newRefreshToken.Token,
            ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.Value.AccessTokenExpirationMinutes),
            User = MapToUserDto(token.User)
        };
    }

    private async Task<RefreshToken> GenerateRefreshTokenAsync(int userId, string createdByIp)
    {
        // Check token limit per user
        var activeTokensCount = await _context.RefreshTokens
            .CountAsync(rt => rt.UserId == userId && rt.IsActive);

        if (activeTokensCount >= _jwtSettings.Value.MaxRefreshTokensPerUser)
        {
            // Revoke oldest token
            var oldestToken = await _context.RefreshTokens
                .Where(rt => rt.UserId == userId && rt.IsActive)
                .OrderBy(rt => rt.CreatedAt)
                .FirstAsync();
            
            oldestToken.RevokedAt = DateTime.UtcNow;
            oldestToken.RevokedByIp = "system-limit";
        }

        var refreshToken = new RefreshToken
        {
            Token = _jwtService.GenerateRefreshToken(),
            UserId = userId,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.Value.RefreshTokenExpirationDays),
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = createdByIp
        };

        _context.RefreshTokens.Add(refreshToken);
        return refreshToken;
    }

    private async Task CleanupExpiredRefreshTokensAsync(int userId)
    {
        var expiredTokens = await _context.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.ExpiresAt < DateTime.UtcNow)
            .ToListAsync();

        _context.RefreshTokens.RemoveRange(expiredTokens);
    }

    private static UserDto MapToUserDto(User user)
    {
        return new UserDto
        {
            UserId = user.UserId,
            Username = user.Username,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            IsEmailVerified = user.IsEmailVerified,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt
        };
    }
}
```

### 3.3 Nhiệm vụ 3: Chuẩn hóa API Contracts

#### 3.3.1 Mục tiêu
- Sử dụng NSwag để generate TypeScript client
- Đồng bộ DTOs giữa backend và frontend
- Cập nhật hooks và stores

#### 3.3.2 Thực hiện

**Bước 1: Cài đặt NSwag**

*API/OKX.Cosmos.Api.csproj*
```xml
<PackageReference Include="NSwag.AspNetCore" Version="14.0.3" />
<PackageReference Include="NSwag.MSBuild" Version="14.0.3">
  <PrivateAssets>all</PrivateAssets>
  <IncludeAssets>runtime; build; native; contentfiles; analyzers</IncludeAssets>
</PackageReference>
```

**Bước 2: Cấu hình NSwag trong Program.cs**

*API/Program.cs*
```csharp
// Add Swagger/OpenAPI with detailed configuration
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo 
    { 
        Title = "OKX Cosmos API", 
        Version = "v1",
        Description = "OKX Cosmos Trading Platform API"
    });
    
    // Include XML comments
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }
    
    // Add JWT authentication
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Configure NSwag
builder.Services.AddOpenApiDocument(config =>
{
    config.PostProcess = document =>
    {
        document.Info.Version = "v1";
        document.Info.Title = "OKX Cosmos API";
        document.Info.Description = "OKX Cosmos Trading Platform API";
    };
});
```

**Bước 3: Tạo NSwag Configuration File**

*nswag.json*
```json
{
  "runtime": "Net80",
  "defaultVariables": null,
  "documentGenerator": {
    "aspNetCoreToOpenApi": {
      "project": "src/Api/OKX.Cosmos.Api.csproj",
      "msBuildProjectExtensionsPath": null,
      "configuration": null,
      "runtime": null,
      "targetFramework": null,
      "noBuild": false,
      "msBuildOutputPath": null,
      "verbose": true,
      "workingDirectory": null,
      "aspNetCoreEnvironment": "Development",
      "output": "src/Api/swagger.json",
      "newLineBehavior": "Auto"
    }
  },
  "codeGenerators": {
    "openApiToTypeScriptClient": {
      "className": "ApiClient",
      "moduleName": "",
      "namespace": "",
      "typeScriptVersion": 5.0,
      "template": "Fetch",
      "promiseType": "Promise",
      "httpClass": "HttpClass",
      "withCredentials": false,
      "useSingletonProvider": false,
      "injectionTokenType": "OpaqueToken",
      "rxJsVersion": 7.0,
      "dateTimeType": "Date",
      "nullValue": "Undefined",
      "generateClientClasses": true,
      "generateClientInterfaces": false,
      "generateOptionalParameters": false,
      "exportTypes": true,
      "wrapDtoExceptions": false,
      "exceptionClass": "ApiException",
      "clientBaseClass": null,
      "wrapResponses": false,
      "wrapResponseMethods": [],
      "generateResponseClasses": true,
      "responseClass": "SwaggerResponse",
      "protectedMethods": [],
      "configurationClass": null,
      "useTransformOptionsMethod": false,
      "useTransformResultMethod": false,
      "generateDtoTypes": true,
      "operationGenerationMode": "MultipleClientsFromOperationId",
      "markOptionalProperties": true,
      "generateCloneMethod": false,
      "typeStyle": "Class",
      "classTypes": [],
      "extendedClasses": [],
      "extensionCode": null,
      "generateDefaultValues": true,
      "excludedTypeNames": [],
      "excludedParameterNames": [],
      "handleReferences": false,
      "generateConstructorInterface": true,
      "convertConstructorInterfaceData": false,
      "importRequiredTypes": true,
      "useGetBaseUrlMethod": false,
      "baseUrlTokenName": "API_BASE_URL",
      "queryNullValue": "",
      "useAbortSignal": false,
      "inlineNamedDictionaries": false,
      "inlineNamedAny": false,
      "includeHttpContext": false,
      "treatNullAsOptional": false,
      "output": "src/nextjs-frontend/src/lib/api-client.ts"
    }
  }
}
```

**Bước 4: Thêm Build Script**

*package.json (trong nextjs-frontend)*
```json
{
  "scripts": {
    "generate-api": "nswag run ../../nswag.json",
    "dev": "npm run generate-api && next dev --turbopack --port 3002",
    "build": "npm run generate-api && next build --turbopack"
  }
}
```

**Bước 5: Cập nhật API Service**

*nextjs-frontend/src/lib/api.ts*
```typescript
import { ApiClient, AuthResponse, LoginRequest, RegisterRequest } from './api-client';

class ApiService {
  private client: ApiClient;

  constructor() {
    this.client = new ApiClient('http://localhost:5000');
  }

  // Set authorization token
  setAuthToken(token: string) {
    this.client.configuration = {
      ...this.client.configuration,
      defaultHeaders: {
        ...this.client.configuration?.defaultHeaders,
        'Authorization': `Bearer ${token}`
      }
    };
  }

  // Auth methods using generated client
  async login(request: LoginRequest): Promise<AuthResponse> {
    return await this.client.authLogin(request);
  }

  async register(request: RegisterRequest): Promise<AuthResponse> {
    return await this.client.authRegister(request);
  }

  async refreshToken(refreshToken: string): Promise<AuthResponse> {
    return await this.client.authRefreshToken({ refreshToken });
  }

  // Market methods using generated client
  async getMarkets() {
    return await this.client.marketsGetAll();
  }

  async getMarket(symbol: string) {
    return await this.client.marketsGet(symbol);
  }
}

export const apiService = new ApiService();
```

### 3.4 Nhiệm vụ 4: Integration Testing

#### 3.4.1 Mục tiêu
- Viết integration tests cho authentication flow
- Test market data retrieval
- Setup CI/CD pipeline testing

#### 3.4.2 Thực hiện

**Bước 1: Tạo Test Project**

*tests/OKX.Cosmos.IntegrationTests/OKX.Cosmos.IntegrationTests.csproj*
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="8.0.0" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.InMemory" Version="8.0.0" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.8.0" />
    <PackageReference Include="xunit" Version="2.6.1" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.5.3" />
    <PackageReference Include="FluentAssertions" Version="6.12.0" />
    <PackageReference Include="Bogus" Version="35.0.1" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\src\Api\OKX.Cosmos.Api.csproj" />
    <ProjectReference Include="..\..\src\Shared\OKX.Cosmos.Shared.csproj" />
  </ItemGroup>

</Project>
```

**Bước 2: Test Factory Setup**

*tests/OKX.Cosmos.IntegrationTests/TestWebApplicationFactory.cs*
```csharp
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OKX.Cosmos.Shared.Data;

namespace OKX.Cosmos.IntegrationTests;

public class TestWebApplicationFactory<TProgram> : WebApplicationFactory<TProgram> where TProgram : class
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove the existing DbContext registration
            services.RemoveAll(typeof(DbContextOptions<CosmosDbContext>));
            services.RemoveAll(typeof(CosmosDbContext));

            // Add in-memory database for testing
            services.AddDbContext<CosmosDbContext>(options =>
            {
                options.UseInMemoryDatabase("TestDatabase");
            });

            // Build service provider and ensure database is created
            var serviceProvider = services.BuildServiceProvider();
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();
            context.Database.EnsureCreated();
        });

        builder.UseEnvironment("Testing");
    }
}
```

**Bước 3: Authentication Integration Tests**

*tests/OKX.Cosmos.IntegrationTests/AuthenticationTests.cs*
```csharp
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using OKX.Cosmos.Shared.DTOs;
using Xunit;

namespace OKX.Cosmos.IntegrationTests;

public class AuthenticationTests : IClassFixture<TestWebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory<Program> _factory;

    public AuthenticationTests(TestWebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_WithValidData_ShouldReturnSuccess()
    {
        // Arrange
        var registerRequest = new RegisterRequest
        {
            Username = "testuser",
            Email = "test@example.com",
            Password = "TestPassword123!",
            FirstName = "Test",
            LastName = "User"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/register", registerRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>();
        authResponse.Should().NotBeNull();
        authResponse!.AccessToken.Should().NotBeNullOrEmpty();
        authResponse.RefreshToken.Should().NotBeNullOrEmpty();
        authResponse.User.Username.Should().Be("testuser");
        authResponse.User.Email.Should().Be("test@example.com");
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnSuccess()
    {
        // Arrange - First register a user
        var registerRequest = new RegisterRequest
        {
            Username = "loginuser",
            Email = "login@example.com",
            Password = "LoginPassword123!",
            FirstName = "Login",
            LastName = "User"
        };

        await _client.PostAsJsonAsync("/api/auth/register", registerRequest);

        var loginRequest = new LoginRequest
        {
            UsernameOrEmail = "login@example.com",
            Password = "LoginPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>();
        authResponse.Should().NotBeNull();
        authResponse!.AccessToken.Should().NotBeNullOrEmpty();
        authResponse.RefreshToken.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ShouldReturnUnauthorized()
    {
        // Arrange
        var loginRequest = new LoginRequest
        {
            UsernameOrEmail = "nonexistent@example.com",
            Password = "WrongPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RefreshToken_WithValidToken_ShouldReturnNewTokens()
    {
        // Arrange - Register and login to get refresh token
        var registerRequest = new RegisterRequest
        {
            Username = "refreshuser",
            Email = "refresh@example.com",
            Password = "RefreshPassword123!",
            FirstName = "Refresh",
            LastName = "User"
        };

        var registerResponse = await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
        var authResponse = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>();

        var refreshRequest = new RefreshTokenRequest
        {
            RefreshToken = authResponse!.RefreshToken
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/refresh", refreshRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var newAuthResponse = await response.Content.ReadFromJsonAsync<AuthResponse>();
        newAuthResponse.Should().NotBeNull();
        newAuthResponse!.AccessToken.Should().NotBeNullOrEmpty();
        newAuthResponse.RefreshToken.Should().NotBeNullOrEmpty();
        newAuthResponse.AccessToken.Should().NotBe(authResponse.AccessToken);
    }
}
```

**Bước 4: Market Data Integration Tests**

*tests/OKX.Cosmos.IntegrationTests/MarketDataTests.cs*
```csharp
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using OKX.Cosmos.Shared.DTOs;
using Xunit;

namespace OKX.Cosmos.IntegrationTests;

public class MarketDataTests : IClassFixture<TestWebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory<Program> _factory;

    public MarketDataTests(TestWebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetMarkets_WithoutAuthentication_ShouldReturnSuccess()
    {
        // Act
        var response = await _client.GetAsync("/api/markets");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var markets = await response.Content.ReadFromJsonAsync<List<MarketListDto>>();
        markets.Should().NotBeNull();
    }

    [Fact]
    public async Task GetMarket_WithValidSymbol_ShouldReturnMarketDetails()
    {
        // Arrange
        var accessToken = await GetAccessTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Act
        var response = await _client.GetAsync("/api/markets/BTC-USDT");

        // Assert
        response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.NotFound);
        
        if (response.StatusCode == HttpStatusCode.OK)
        {
            var market = await response.Content.ReadFromJsonAsync<MarketDetailDto>();
            market.Should().NotBeNull();
            market!.Symbol.Should().Be("BTC-USDT");
        }
    }

    [Fact]
    public async Task GetMarkets_WithAuthentication_ShouldIncludeWatchlistInfo()
    {
        // Arrange
        var accessToken = await GetAccessTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Act
        var response = await _client.GetAsync("/api/markets");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var markets = await response.Content.ReadFromJsonAsync<List<MarketListDto>>();
        markets.Should().NotBeNull();
    }

    private async Task<string> GetAccessTokenAsync()
    {
        var registerRequest = new RegisterRequest
        {
            Username = $"testuser_{Guid.NewGuid():N}",
            Email = $"test_{Guid.NewGuid():N}@example.com",
            Password = "TestPassword123!",
            FirstName = "Test",
            LastName = "User"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
        var authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>();
        
        return authResponse!.AccessToken;
    }
}
```

## 4. Migration Steps

### 4.1 Thứ tự Thực hiện
1. **Database Migration** (Ưu tiên cao)
2. **Authentication Fixes** (Ưu tiên cao)
3. **API Contract Standardization** (Ưu tiên trung bình)
4. **Integration Testing** (Ưu tiên trung bình)

### 4.2 Rollback Plan
- Backup database trước khi migration
- Giữ lại cấu hình cũ trong appsettings.backup.json
- Version control cho tất cả thay đổi
- Test rollback procedure trên staging environment

## 5. Risk Assessment

### 5.1 High Risk
- **Database migration**: Có thể mất dữ liệu nếu không backup
- **Authentication changes**: Có thể làm mất session của users

### 5.2 Medium Risk
- **API contract changes**: Có thể break frontend tạm thời
- **Testing setup**: Có thể ảnh hưởng đến CI/CD pipeline

### 5.3 Mitigation Strategies
- Thực hiện trên staging environment trước
- Backup đầy đủ trước khi thay đổi
- Implement feature flags cho các thay đổi lớn
- Monitoring và alerting cho production

## 6. Success Metrics

### 6.1 Technical Metrics
- Database consistency: 100% đồng bộ giữa API và Worker
- Authentication security: BCrypt hashing implemented
- API contract accuracy: 0 type mismatches
- Test coverage: >80% cho critical flows

### 6.2 Operational Metrics
- Deployment success rate: >95%
- System stability: <1% error rate
- Performance: No degradation in response times

## 7. Timeline

### Phase 1 (Week 1): Database Unification
- Days 1-2: Update connection strings and configurations
- Days 3-4: Test database migrations
- Day 5: Deploy to staging

### Phase 2 (Week 2): Authentication Fixes
- Days 1-3: Implement password hashing and refresh token policies
- Days 4-5: Test authentication flows

### Phase 3 (Week 3): API Standardization
- Days 1-3: Setup NSwag and generate TypeScript client
- Days 4-5: Update frontend hooks and stores

### Phase 4 (Week 4): Integration Testing
- Days 1-3: Write and implement integration tests
- Days 4-5: Setup CI/CD pipeline integration

## 8. Conclusion

Kế hoạch chuẩn hóa này sẽ giải quyết các vấn đề cốt lõi về tính nhất quán và ổn định của hệ thống OKX Cosmos. Việc thực hiện theo đúng thứ tự và timeline sẽ đảm bảo hệ thống hoạt động ổn định và sẵn sàng cho việc phát triển các tính năng mới.