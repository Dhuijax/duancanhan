# OKX Cosmos Test Suite

This project contains comprehensive tests for the OKX Cosmos cryptocurrency trading platform.

## 🏗️ Test Architecture

The test suite is organized into the following categories:

### Integration Tests (`Integration/`)
- **AuthenticationIntegrationTests**: End-to-end authentication flow testing
- **MarketDataIntegrationTests**: Market data API endpoint testing
- **SignalRIntegrationTests**: Real-time communication testing

### Unit Tests (`Unit/`)
- **AuthServiceTests**: Authentication service business logic
- **JwtServiceTests**: JWT token generation and validation
- **MarketDataServiceTests**: Market data service operations
- **PasswordHashingServiceTests**: Password hashing and verification

## 🛠️ Test Infrastructure

### TestApplicationFactory
- Configures in-memory database for isolated testing
- Seeds test data for consistent test scenarios
- Provides clean test environment for each test run

### Dependencies
- **xUnit**: Primary testing framework
- **FluentAssertions**: Readable assertion library
- **Moq**: Mocking framework for dependencies
- **Microsoft.AspNetCore.Mvc.Testing**: Integration testing support
- **Microsoft.EntityFrameworkCore.InMemory**: In-memory database for testing
- **Microsoft.AspNetCore.SignalR.Client**: SignalR client testing

## 🚀 Running Tests

### Using PowerShell Script (Recommended)
```powershell
# Run all tests
.\run-tests.ps1

# Run with coverage
.\run-tests.ps1 -Coverage

# Run specific test category
.\run-tests.ps1 -Filter "Category=Integration"

# Run with verbose output
.\run-tests.ps1 -Verbose
```

### Using .NET CLI
```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test --collect:"XPlat Code Coverage"

# Run specific test class
dotnet test --filter "ClassName=AuthServiceTests"

# Run specific test method
dotnet test --filter "MethodName=LoginAsync_WithValidCredentials_ShouldReturnAuthResponse"
```

### Using Visual Studio
1. Open the solution in Visual Studio
2. Go to **Test** → **Run All Tests**
3. Use **Test Explorer** to run specific tests

## 📊 Test Coverage

The test suite aims for comprehensive coverage of:

- ✅ Authentication flows (registration, login, token refresh, logout)
- ✅ Market data operations (markets, candles, trades, order book)
- ✅ Real-time communication (SignalR connections and groups)
- ✅ Security features (JWT validation, password hashing)
- ✅ Error handling and edge cases
- ✅ Data validation and business rules

## 🧪 Test Data

### Seeded Test Data
The `TestApplicationFactory` seeds the following test data:

#### Users
- Test user with valid credentials for authentication testing
- Admin user for role-based testing

#### Markets
- **BTC-USDT**: Active market with full data
- **ETH-USDT**: Active market with trading data
- **ADA-USDT**: Inactive market for testing filters

#### Market Data
- Real-time price data for active markets
- Historical candle data with various intervals
- Trade history with buy/sell sides
- Order book entries for depth testing

## 🔧 Configuration

### Test Settings
Tests use the following configuration:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "InMemory" // Automatically configured
  },
  "JwtSettings": {
    "SecretKey": "Test-Secret-Key-For-Testing-Purposes-Only",
    "Issuer": "OKX.Cosmos.Test",
    "Audience": "OKX.Cosmos.Test.Client",
    "AccessTokenExpirationMinutes": 15,
    "RefreshTokenExpirationDays": 7
  }
}
```

### Environment Variables
No special environment variables are required for testing. All configuration is handled internally.

## 📝 Writing New Tests

### Integration Test Example
```csharp
[Fact]
public async Task GetMarkets_ShouldReturnActiveMarkets()
{
    // Arrange
    var client = _factory.CreateClient();
    
    // Act
    var response = await client.GetAsync("/api/markets");
    
    // Assert
    response.StatusCode.Should().Be(HttpStatusCode.OK);
    var markets = await response.Content.ReadFromJsonAsync<List<MarketDto>>();
    markets.Should().NotBeEmpty();
}
```

### Unit Test Example
```csharp
[Fact]
public async Task LoginAsync_WithValidCredentials_ShouldReturnAuthResponse()
{
    // Arrange
    var loginDto = new LoginDto { Email = "test@example.com", Password = "password" };
    
    // Act
    var result = await _authService.LoginAsync(loginDto);
    
    // Assert
    result.Should().NotBeNull();
    result.AccessToken.Should().NotBeNullOrEmpty();
}
```

## 🐛 Debugging Tests

### Common Issues
1. **Database conflicts**: Each test uses a unique in-memory database
2. **Async operations**: Ensure proper `await` usage in async tests
3. **Time-sensitive tests**: Use `BeCloseTo()` for DateTime comparisons
4. **Mock setup**: Verify all required mocks are properly configured

### Debugging Tips
- Use `_output.WriteLine()` for test output (inject `ITestOutputHelper`)
- Set breakpoints in test methods
- Use `--verbosity detailed` for more test information
- Check test logs for detailed error messages

## 📈 Continuous Integration

Tests are designed to run in CI/CD environments:

- ✅ No external dependencies required
- ✅ Deterministic test results
- ✅ Fast execution (< 30 seconds for full suite)
- ✅ Parallel execution support
- ✅ Coverage reporting compatible

## 🔄 Maintenance

### Regular Tasks
- Update test data when business rules change
- Add tests for new features
- Maintain test coverage above 80%
- Review and update integration tests for API changes
- Clean up obsolete tests

### Best Practices
- Keep tests focused and independent
- Use descriptive test names
- Follow AAA pattern (Arrange, Act, Assert)
- Mock external dependencies
- Test both success and failure scenarios