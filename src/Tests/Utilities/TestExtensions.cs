using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR.Client;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Models;
using OKX.Cosmos.Shared.Services;

namespace OKX.Cosmos.Tests.Utilities;

/// <summary>
/// Extension methods for testing
/// </summary>
public static class TestExtensions
{
    /// <summary>
    /// Extension method to assert successful API response
    /// </summary>
    public static async Task<ApiResponse<T>> ShouldBeSuccessfulAsync<T>(this HttpResponseMessage response)
    {
        response.Should().NotBeNull();
        response.IsSuccessStatusCode.Should().BeTrue($"Expected successful status code, but got {response.StatusCode}");
        
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<T>>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        
        return apiResponse;
    }

    /// <summary>
    /// Extension method to assert error API response
    /// </summary>
    public static async Task<ApiErrorResponse> ShouldBeErrorAsync(this HttpResponseMessage response, System.Net.HttpStatusCode expectedStatusCode)
    {
        response.Should().NotBeNull();
        response.StatusCode.Should().Be(expectedStatusCode);
        
        var errorResponse = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        errorResponse.Should().NotBeNull();
        errorResponse!.Success.Should().BeFalse();
        errorResponse.Message.Should().NotBeNullOrEmpty();
        errorResponse.StatusCode.Should().Be((int)expectedStatusCode);
        
        return errorResponse;
    }

    /// <summary>
    /// Extension method to assert validation error response
    /// </summary>
    public static async Task<ApiErrorResponse> ShouldBeValidationErrorAsync(this HttpResponseMessage response, params string[] expectedFields)
    {
        var errorResponse = await response.ShouldBeErrorAsync(System.Net.HttpStatusCode.BadRequest);
        
        if (expectedFields.Length > 0)
        {
            errorResponse.ValidationErrors.Should().NotBeNull();
            
            foreach (var field in expectedFields)
            {
                errorResponse.ValidationErrors!.Should().ContainKey(field, $"Expected validation error for field '{field}'");
            }
        }
        
        return errorResponse;
    }

    /// <summary>
    /// Extension method to wait for SignalR message
    /// </summary>
    public static async Task<T> WaitForMessageAsync<T>(this HubConnection connection, string methodName, TimeSpan? timeout = null)
    {
        var timeoutSpan = timeout ?? TimeSpan.FromSeconds(5);
        var tcs = new TaskCompletionSource<T>();
        
        using var cts = new CancellationTokenSource(timeoutSpan);
        cts.Token.Register(() => tcs.TrySetCanceled());
        
        var subscription = connection.On<T>(methodName, message =>
        {
            tcs.TrySetResult(message);
        });
        
        try
        {
            return await tcs.Task;
        }
        finally
        {
            subscription.Dispose();
        }
    }

    /// <summary>
    /// Extension method to wait for any SignalR message
    /// </summary>
    public static async Task<bool> WaitForAnyMessageAsync(this HubConnection connection, string methodName, TimeSpan? timeout = null)
    {
        var timeoutSpan = timeout ?? TimeSpan.FromSeconds(5);
        var tcs = new TaskCompletionSource<bool>();
        
        using var cts = new CancellationTokenSource(timeoutSpan);
        cts.Token.Register(() => tcs.TrySetResult(false));
        
        var subscription = connection.On(methodName, () =>
        {
            tcs.TrySetResult(true);
        });
        
        try
        {
            return await tcs.Task;
        }
        finally
        {
            subscription.Dispose();
        }
    }

    /// <summary>
    /// Extension method to assert market data structure
    /// </summary>
    public static void ShouldBeValidMarketData(this MarketDto market)
    {
        market.Should().NotBeNull();
        market.Symbol.Should().NotBeNullOrEmpty();
        market.BaseCurrency.Should().NotBeNullOrEmpty();
        market.QuoteCurrency.Should().NotBeNullOrEmpty();
        if (market.LastPrice.HasValue)
            market.LastPrice.Value.Should().BeGreaterOrEqualTo(0);
        if (market.Volume24h.HasValue)
            market.Volume24h.Value.Should().BeGreaterOrEqualTo(0);
    }

    /// <summary>
    /// Extension method to assert candle data structure
    /// </summary>
    public static void ShouldBeValidCandle(this CandleDto candle)
    {
        candle.Should().NotBeNull();
        candle.Open.Should().BeGreaterThan(0);
        candle.High.Should().BeGreaterThan(0);
        candle.Low.Should().BeGreaterThan(0);
        candle.Close.Should().BeGreaterThan(0);
        candle.Volume.Should().BeGreaterOrEqualTo(0);
        candle.Ts.Should().BeBefore(DateTime.UtcNow.AddMinutes(1));
        
        // OHLC validation (only if values are not null)
        if (candle.High.HasValue && candle.Open.HasValue)
            candle.High.Value.Should().BeGreaterOrEqualTo(candle.Open.Value);
        if (candle.High.HasValue && candle.Close.HasValue)
            candle.High.Value.Should().BeGreaterOrEqualTo(candle.Close.Value);
        if (candle.High.HasValue && candle.Low.HasValue)
            candle.High.Value.Should().BeGreaterOrEqualTo(candle.Low.Value);
        if (candle.Low.HasValue && candle.Open.HasValue)
            candle.Low.Value.Should().BeLessOrEqualTo(candle.Open.Value);
        if (candle.Low.HasValue && candle.Close.HasValue)
            candle.Low.Value.Should().BeLessOrEqualTo(candle.Close.Value);
    }

    /// <summary>
    /// Extension method to assert trade data structure
    /// </summary>
    public static void ShouldBeValidTrade(this Trade trade)
    {
        trade.Should().NotBeNull();
        trade.Price.Should().BeGreaterThan(0);
        trade.Qty.Should().BeGreaterThan(0);
        trade.Side.Should().BeOneOf("buy", "sell");
        trade.Timestamp.Should().BeBefore(DateTime.UtcNow.AddMinutes(1));
    }

    /// <summary>
    /// Extension method to assert order book structure
    /// </summary>
    public static void ShouldBeValidOrderBook(this OrderBookDto orderBook)
    {
        orderBook.Should().NotBeNull();
        orderBook.Symbol.Should().NotBeNullOrEmpty();
        orderBook.Bids.Should().NotBeNull();
        orderBook.Asks.Should().NotBeNull();
        orderBook.Ts.Should().BeBefore(DateTime.UtcNow.AddMinutes(1));

        // Validate bid/ask structure
        foreach (var bid in orderBook.Bids)
        {
            bid.Price.Should().BeGreaterThan(0);
            bid.Size.Should().BeGreaterThan(0);
        }

        foreach (var ask in orderBook.Asks)
        {
            ask.Price.Should().BeGreaterThan(0);
            ask.Size.Should().BeGreaterThan(0);
        }

        // Bids should be sorted descending, asks ascending
        if (orderBook.Bids.Count > 1)
        {
            for (int i = 1; i < orderBook.Bids.Count; i++)
            {
                orderBook.Bids[i].Price.Should().BeLessOrEqualTo(orderBook.Bids[i - 1].Price);
            }
        }

        if (orderBook.Asks.Count > 1)
        {
            for (int i = 1; i < orderBook.Asks.Count; i++)
            {
                orderBook.Asks[i].Price.Should().BeGreaterOrEqualTo(orderBook.Asks[i - 1].Price);
            }
        }
    }

    /// <summary>
    /// Extension method to assert user profile structure
    /// </summary>
    public static void ShouldBeValidUserProfile(this UserDto profile)
    {
        profile.Should().NotBeNull();
        profile.UserId.Should().BeGreaterThan(0);
        profile.Username.Should().NotBeNullOrEmpty();
        profile.Email.Should().NotBeNullOrEmpty();
        profile.Email.Should().Contain("@");
        profile.FirstName.Should().NotBeNullOrEmpty();
        profile.LastName.Should().NotBeNullOrEmpty();
        // IsEmailVerified is a boolean, so we just check it exists
        profile.CreatedAt.Should().BeBefore(DateTime.UtcNow.AddMinutes(1));
    }

    /// <summary>
    /// Extension method to assert authentication response structure
    /// </summary>
    public static void ShouldBeValidAuthResponse(this AuthResponse authResponse)
    {
        authResponse.Should().NotBeNull();
        authResponse.AccessToken.Should().NotBeNullOrEmpty();
        authResponse.RefreshToken.Should().NotBeNullOrEmpty();
        authResponse.User.Should().NotBeNull();
        authResponse.User.ShouldBeValidUserProfile();
        
        // Validate JWT token structure
        TestHelpers.IsValidJwtToken(authResponse.AccessToken).Should().BeTrue();
        TestHelpers.IsValidJwtToken(authResponse.RefreshToken).Should().BeTrue();
    }

    /// <summary>
    /// Extension method to assert alert structure
    /// </summary>
    public static void ShouldBeValidAlert(this PriceAlertDto alert)
    {
        alert.Should().NotBeNull();
        alert.AlertId.Should().BeGreaterThan(0);
        alert.MarketId.Should().BeGreaterThan(0);
        alert.Condition.Should().BeOneOf(AlertCondition.Above, AlertCondition.Below);
        alert.TargetPrice.Should().BeGreaterThan(0);
        alert.Status.Should().BeOneOf(AlertStatus.Active, AlertStatus.Triggered, AlertStatus.Expired, AlertStatus.Disabled, AlertStatus.Read);
        alert.CreatedAt.Should().BeBefore(DateTime.UtcNow.AddMinutes(1));
    }

    /// <summary>
    /// Extension method to assert watchlist structure
    /// </summary>
    public static void ShouldBeValidWatchlist(this WatchlistDto watchlist)
    {
        watchlist.Should().NotBeNull();
        watchlist.WatchlistId.Should().BeGreaterThan(0);
        watchlist.Name.Should().NotBeNullOrEmpty();
        watchlist.CreatedAt.Should().BeBefore(DateTime.UtcNow.AddMinutes(1));
        watchlist.Items.Should().NotBeNull();
    }

    /// <summary>
    /// Extension method to assert portfolio structure
    /// </summary>
    public static void ShouldBeValidPortfolio(this PortfolioDto portfolio)
    {
        portfolio.Should().NotBeNull();
        portfolio.PortfolioId.Should().BeGreaterThan(0);
        portfolio.Name.Should().NotBeNullOrEmpty();
        portfolio.TotalValue.Should().BeGreaterOrEqualTo(0);
        portfolio.CreatedAt.Should().BeBefore(DateTime.UtcNow.AddMinutes(1));
    }

    /// <summary>
    /// Extension method to assert paginated response structure
    /// </summary>
    public static void ShouldBeValidPaginatedResponse<T>(this PaginatedResponse<T> response, int expectedPage, int expectedPageSize)
    {
        response.Should().NotBeNull();
        response.Pagination.CurrentPage.Should().Be(expectedPage);
        response.Pagination.PageSize.Should().Be(expectedPageSize);
        response.Pagination.TotalCount.Should().BeGreaterOrEqualTo(0);
        response.Pagination.TotalPages.Should().BeGreaterOrEqualTo(0);
        response.Data.Should().NotBeNull();
        response.Data.Count().Should().BeLessOrEqualTo(expectedPageSize);
        
        if (response.Pagination.TotalCount > 0)
        {
            response.Pagination.TotalPages.Should().BeGreaterThan(0);
            response.Pagination.TotalPages.Should().Be((int)Math.Ceiling((double)response.Pagination.TotalCount / expectedPageSize));
        }
        else
        {
            response.Pagination.TotalPages.Should().Be(0);
            response.Data.Should().BeEmpty();
        }
    }

    /// <summary>
    /// Extension method to assert HTTP response has correct headers
    /// </summary>
    public static void ShouldHaveSecurityHeaders(this HttpResponseMessage response)
    {
        response.Should().NotBeNull();
        response.Headers.Should().ContainKey("X-Content-Type-Options");
        response.Headers.Should().ContainKey("X-Frame-Options");
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");
        response.Content.Headers.ContentType?.CharSet.Should().Be("utf-8");
    }

    /// <summary>
    /// Extension method to assert collection is ordered
    /// </summary>
    public static void ShouldBeOrderedBy<T, TKey>(this IEnumerable<T> collection, Func<T, TKey> keySelector, bool descending = false) where TKey : IComparable<TKey>
    {
        var list = collection.ToList();
        if (list.Count <= 1) return;

        for (int i = 1; i < list.Count; i++)
        {
            var current = keySelector(list[i]);
            var previous = keySelector(list[i - 1]);
            
            if (descending)
            {
                current.CompareTo(previous).Should().BeLessOrEqualTo(0, $"Collection should be ordered descending by {keySelector.Method.Name}");
            }
            else
            {
                current.CompareTo(previous).Should().BeGreaterOrEqualTo(0, $"Collection should be ordered ascending by {keySelector.Method.Name}");
            }
        }
    }

    /// <summary>
    /// Extension method to assert decimal values are approximately equal
    /// </summary>
    public static void ShouldBeApproximately(this decimal actual, decimal expected, decimal tolerance = 0.01m)
    {
        Math.Abs(actual - expected).Should().BeLessOrEqualTo(tolerance, 
            $"Expected {actual} to be approximately {expected} within tolerance {tolerance}");
    }

    /// <summary>
    /// Extension method to assert DateTime values are approximately equal
    /// </summary>
    public static void ShouldBeApproximately(this DateTime actual, DateTime expected, TimeSpan? tolerance = null)
    {
        var defaultTolerance = tolerance ?? TimeSpan.FromSeconds(1);
        Math.Abs((actual - expected).TotalMilliseconds).Should().BeLessOrEqualTo(defaultTolerance.TotalMilliseconds,
            $"Expected {actual} to be approximately {expected} within tolerance {defaultTolerance}");
    }
}