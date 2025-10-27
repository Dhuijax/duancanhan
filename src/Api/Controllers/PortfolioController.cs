using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OKX.Cosmos.Shared.Controllers;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Services;
using System.Security.Claims;

namespace OKX.Cosmos.Api.Controllers;

[Route("api/[controller]")]
[Authorize]
public class PortfolioController : BaseApiController
{
    private readonly IPortfolioService _portfolioService;
    private readonly ILogger<PortfolioController> _logger;

    public PortfolioController(IPortfolioService portfolioService, ILogger<PortfolioController> logger)
    {
        _portfolioService = portfolioService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PortfolioDto>>> GetPortfolios()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            var portfolios = await _portfolioService.GetUserPortfoliosAsync(userId.Value);
            return Ok(portfolios);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting portfolios for user {UserId}", GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while getting portfolios" });
        }
    }

    [HttpGet("{portfolioId}")]
    public async Task<ActionResult<PortfolioDto>> GetPortfolio(int portfolioId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            var portfolio = await _portfolioService.GetPortfolioAsync(portfolioId, userId.Value);
            
            if (portfolio == null)
            {
                return NotFound(new { message = "Portfolio not found" });
            }

            return Ok(portfolio);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting portfolio {PortfolioId} for user {UserId}", portfolioId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while getting portfolio" });
        }
    }

    [HttpGet("{portfolioId}/summary")]
    public async Task<ActionResult<PortfolioSummaryDto>> GetPortfolioSummary(int portfolioId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            var summary = await _portfolioService.GetPortfolioSummaryAsync(portfolioId, userId.Value);
            return Ok(summary);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Get portfolio summary failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting portfolio summary {PortfolioId} for user {UserId}", portfolioId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while getting portfolio summary" });
        }
    }

    [HttpPost]
    public async Task<ActionResult<PortfolioDto>> CreatePortfolio([FromBody] CreatePortfolioRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            var portfolio = await _portfolioService.CreatePortfolioAsync(userId.Value, request);
            return CreatedAtAction(nameof(GetPortfolio), new { portfolioId = portfolio.PortfolioId }, portfolio);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Create portfolio failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating portfolio for user {UserId}", GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while creating portfolio" });
        }
    }

    [HttpPut("{portfolioId}")]
    public async Task<ActionResult<PortfolioDto>> UpdatePortfolio(int portfolioId, [FromBody] UpdatePortfolioRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            var portfolio = await _portfolioService.UpdatePortfolioAsync(portfolioId, userId.Value, request);
            return Ok(portfolio);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Update portfolio failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Update portfolio failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating portfolio {PortfolioId} for user {UserId}", portfolioId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while updating portfolio" });
        }
    }

    [HttpDelete("{portfolioId}")]
    public async Task<ActionResult> DeletePortfolio(int portfolioId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            await _portfolioService.DeletePortfolioAsync(portfolioId, userId.Value);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Delete portfolio failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting portfolio {PortfolioId} for user {UserId}", portfolioId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while deleting portfolio" });
        }
    }

    [HttpGet("{portfolioId}/transactions")]
    public async Task<ActionResult<IEnumerable<PortfolioTransactionDto>>> GetPortfolioTransactions(
        int portfolioId, 
        [FromQuery] int page = 1, 
        [FromQuery] int pageSize = 50)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            var transactions = await _portfolioService.GetPortfolioTransactionsAsync(portfolioId, userId.Value, page, pageSize);
            return Ok(transactions);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Get portfolio transactions failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting portfolio transactions {PortfolioId} for user {UserId}", portfolioId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while getting portfolio transactions" });
        }
    }

    [HttpPost("{portfolioId}/transactions")]
    public async Task<ActionResult<PortfolioTransactionDto>> AddTransaction(int portfolioId, [FromBody] CreateTransactionRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            var transaction = await _portfolioService.AddTransactionAsync(portfolioId, userId.Value, request);
            return Ok(transaction);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Add transaction failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding transaction to portfolio {PortfolioId} for user {UserId}", portfolioId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while adding transaction" });
        }
    }

    [HttpPut("transactions/{transactionId}")]
    public async Task<ActionResult<PortfolioTransactionDto>> UpdateTransaction(int transactionId, [FromBody] UpdateTransactionRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            var transaction = await _portfolioService.UpdateTransactionAsync(transactionId, userId.Value, request);
            return Ok(transaction);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Update transaction failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating transaction {TransactionId} for user {UserId}", transactionId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while updating transaction" });
        }
    }

    [HttpDelete("transactions/{transactionId}")]
    public async Task<ActionResult> DeleteTransaction(int transactionId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            await _portfolioService.DeleteTransactionAsync(transactionId, userId.Value);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Delete transaction failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting transaction {TransactionId} for user {UserId}", transactionId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while deleting transaction" });
        }
    }

    [HttpPost("{portfolioId}/recalculate")]
    public async Task<ActionResult> RecalculatePortfolioValues(int portfolioId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }
            
            // Verify user owns the portfolio
            var portfolio = await _portfolioService.GetPortfolioAsync(portfolioId, userId.Value);
            if (portfolio == null)
            {
                return NotFound(new { message = "Portfolio not found" });
            }

            await _portfolioService.RecalculatePortfolioValuesAsync(portfolioId);
            return Ok(new { message = "Portfolio values recalculated successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recalculating portfolio values {PortfolioId} for user {UserId}", portfolioId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while recalculating portfolio values" });
        }
    }


}

