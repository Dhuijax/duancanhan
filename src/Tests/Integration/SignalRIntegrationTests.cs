using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Controllers;
using Xunit;

namespace OKX.Cosmos.Tests.Integration;

public class SignalRIntegrationTests : IClassFixture<TestApplicationFactory<Program>>, IAsyncDisposable
{
    private readonly TestApplicationFactory<Program> _factory;
    private readonly HttpClient _httpClient;
    private HubConnection? _hubConnection;

    public SignalRIntegrationTests(TestApplicationFactory<Program> factory)
    {
        _factory = factory;
        _httpClient = _factory.CreateClient();
    }

    private async Task<HubConnection> CreateHubConnectionAsync(string? accessToken = null)
    {
        var hubConnectionBuilder = new HubConnectionBuilder()
            .WithUrl(_factory.Server.BaseAddress + "hubs/marketdata", options =>
            {
                options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
                if (!string.IsNullOrEmpty(accessToken))
                {
                    options.AccessTokenProvider = () => Task.FromResult(accessToken);
                }
            });

        var connection = hubConnectionBuilder.Build();
        await connection.StartAsync();
        return connection;
    }

    private async Task<string> GetAccessTokenAsync()
    {
        // First register a user
        var registerRequest = new RegisterRequest
        {
            Email = "signalr-test@example.com",
            Password = "TestPassword123!",
            Username = "signalrtest",
            FirstName = "SignalR",
            LastName = "Test"
        };

        await _httpClient.PostAsJsonAsync("/api/auth/register", registerRequest);

        // Then login
        var loginRequest = new LoginRequest
        {
            UsernameOrEmail = "signalr-test@example.com",
            Password = "TestPassword123!"
        };

        var response = await _httpClient.PostAsJsonAsync("/api/auth/login", loginRequest);
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        return apiResponse!.Data!.AccessToken;
    }

    [Fact]
    public async Task ConnectToMarketDataHub_WithValidToken_ShouldConnect()
    {
        // Arrange
        var accessToken = await GetAccessTokenAsync();

        // Act
        _hubConnection = await CreateHubConnectionAsync(accessToken);

        // Assert
        _hubConnection.State.Should().Be(HubConnectionState.Connected);
    }

    [Fact]
    public async Task ConnectToMarketDataHub_WithoutToken_ShouldFail()
    {
        // Act & Assert
        var exception = await Assert.ThrowsAsync<HttpRequestException>(
            async () => await CreateHubConnectionAsync());
        
        exception.Message.Should().Contain("401");
    }

    [Fact]
    public async Task JoinMarketGroup_ShouldReceiveMarketUpdates()
    {
        // Arrange
        var accessToken = await GetAccessTokenAsync();
        _hubConnection = await CreateHubConnectionAsync(accessToken);
        
        var receivedUpdates = new List<MarketDataDto>();
        var updateReceived = new TaskCompletionSource<bool>();

        _hubConnection.On<MarketDataDto>("MarketDataUpdate", (marketData) =>
        {
            receivedUpdates.Add(marketData);
            updateReceived.SetResult(true);
        });

        // Act
        await _hubConnection.InvokeAsync("JoinMarketGroup", "BTC-USDT");

        // Simulate market data update (this would normally come from the ingestion service)
        // For testing, we'll trigger it manually through the service
        using var scope = _factory.Services.CreateScope();
        var marketDataService = scope.ServiceProvider.GetRequiredService<OKX.Cosmos.Api.Services.IMarketDataService>();
        
        // Wait a moment for the group join to complete
        await Task.Delay(100);

        // Trigger a market data update
        await marketDataService.BroadcastMarketDataAsync(new MarketDataDto
        {
            Symbol = "BTC-USDT",
            LastPrice = 46000.00m,
            Volume24h = 1100000.00m,
            Change24h = 3.0m,
            High24h = 47000.00m,
            Low24h = 45000.00m,
            UpdatedAt = DateTime.UtcNow
        });

        // Assert
        var completed = await updateReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        completed.Should().BeTrue("Should receive market data update within 5 seconds");
        
        receivedUpdates.Should().HaveCount(1);
        var update = receivedUpdates.First();
        update.Symbol.Should().Be("BTC-USDT");
        update.LastPrice.Should().Be(46000.00m);
    }

    [Fact]
    public async Task LeaveMarketGroup_ShouldStopReceivingUpdates()
    {
        // Arrange
        var accessToken = await GetAccessTokenAsync();
        _hubConnection = await CreateHubConnectionAsync(accessToken);
        
        var receivedUpdates = new List<MarketDataDto>();
        _hubConnection.On<MarketDataDto>("MarketDataUpdate", (marketData) =>
        {
            receivedUpdates.Add(marketData);
        });

        // Join group first
        await _hubConnection.InvokeAsync("JoinMarketGroup", "BTC-USDT");
        await Task.Delay(100);

        // Leave group
        await _hubConnection.InvokeAsync("LeaveMarketGroup", "BTC-USDT");
        await Task.Delay(100);

        // Act - Trigger market data update
        using var scope = _factory.Services.CreateScope();
        var marketDataService = scope.ServiceProvider.GetRequiredService<OKX.Cosmos.Api.Services.IMarketDataService>();
        
        await marketDataService.BroadcastMarketDataAsync(new MarketDataDto
        {
            Symbol = "BTC-USDT",
            LastPrice = 47000.00m,
            Volume24h = 1200000.00m,
            Change24h = 4.0m,
            High24h = 48000.00m,
            Low24h = 46000.00m,
            UpdatedAt = DateTime.UtcNow
        });

        // Wait to ensure no updates are received
        await Task.Delay(1000);

        // Assert
        receivedUpdates.Should().BeEmpty("Should not receive updates after leaving group");
    }

    [Fact]
    public async Task JoinMultipleGroups_ShouldReceiveUpdatesForAllGroups()
    {
        // Arrange
        var accessToken = await GetAccessTokenAsync();
        _hubConnection = await CreateHubConnectionAsync(accessToken);
        
        var receivedUpdates = new List<MarketDataDto>();
        var btcUpdateReceived = new TaskCompletionSource<bool>();
        var ethUpdateReceived = new TaskCompletionSource<bool>();

        _hubConnection.On<MarketDataDto>("MarketDataUpdate", (marketData) =>
        {
            receivedUpdates.Add(marketData);
            if (marketData.Symbol == "BTC-USDT")
                btcUpdateReceived.TrySetResult(true);
            if (marketData.Symbol == "ETH-USDT")
                ethUpdateReceived.TrySetResult(true);
        });

        // Act
        await _hubConnection.InvokeAsync("JoinMarketGroup", "BTC-USDT");
        await _hubConnection.InvokeAsync("JoinMarketGroup", "ETH-USDT");
        await Task.Delay(100);

        // Trigger updates for both markets
        using var scope = _factory.Services.CreateScope();
        var marketDataService = scope.ServiceProvider.GetRequiredService<OKX.Cosmos.Api.Services.IMarketDataService>();
        
        await marketDataService.BroadcastMarketDataAsync(new MarketDataDto
        {
            Symbol = "BTC-USDT",
            LastPrice = 46000.00m,
            Volume24h = 1100000.00m,
            Change24h = 3.0m,
            High24h = 47000.00m,
            Low24h = 45000.00m,
            UpdatedAt = DateTime.UtcNow
        });

        await marketDataService.BroadcastMarketDataAsync(new MarketDataDto
        {
            Symbol = "ETH-USDT",
            LastPrice = 3100.00m,
            Volume24h = 550000.00m,
            Change24h = 2.5m,
            High24h = 3150.00m,
            Low24h = 3050.00m,
            UpdatedAt = DateTime.UtcNow
        });

        // Assert
        var btcCompleted = await btcUpdateReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var ethCompleted = await ethUpdateReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        
        btcCompleted.Should().BeTrue("Should receive BTC update");
        ethCompleted.Should().BeTrue("Should receive ETH update");
        
        receivedUpdates.Should().HaveCount(2);
        receivedUpdates.Should().Contain(u => u.Symbol == "BTC-USDT");
        receivedUpdates.Should().Contain(u => u.Symbol == "ETH-USDT");
    }

    [Fact]
    public async Task ConnectionDisconnect_ShouldHandleGracefully()
    {
        // Arrange
        var accessToken = await GetAccessTokenAsync();
        _hubConnection = await CreateHubConnectionAsync(accessToken);
        
        var disconnected = new TaskCompletionSource<bool>();
        _hubConnection.Closed += (error) =>
        {
            disconnected.SetResult(true);
            return Task.CompletedTask;
        };

        // Act
        await _hubConnection.StopAsync();

        // Assert
        var completed = await disconnected.Task.WaitAsync(TimeSpan.FromSeconds(5));
        completed.Should().BeTrue("Should handle disconnection gracefully");
        _hubConnection.State.Should().Be(HubConnectionState.Disconnected);
    }

    [Fact]
    public async Task InvalidGroupName_ShouldHandleError()
    {
        // Arrange
        var accessToken = await GetAccessTokenAsync();
        _hubConnection = await CreateHubConnectionAsync(accessToken);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<HubException>(
            async () => await _hubConnection.InvokeAsync("JoinMarketGroup", ""));
        
        exception.Message.Should().Contain("Invalid");
    }

    public async ValueTask DisposeAsync()
    {
        if (_hubConnection != null)
        {
            await _hubConnection.DisposeAsync();
        }
        _httpClient?.Dispose();
    }
}