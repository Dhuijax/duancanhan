using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OKX.Cosmos.Shared.DTOs;
using System.Security.Claims;

namespace OKX.Cosmos.Shared.Controllers;

/// <summary>
/// Base controller providing standardized API responses and common functionality
/// </summary>
[ApiController]
public abstract class BaseApiController : ControllerBase
{


    /// <summary>
    /// Return a successful response with data
    /// </summary>
    protected ActionResult<ApiResponse<T>> Success<T>(T data, string? message = null)
    {
        return Ok(ApiResponse<T>.Ok(data, message));
    }

    /// <summary>
    /// Return a successful response with just a message
    /// </summary>
    protected ActionResult<ApiResponse> Success(string message)
    {
        return Ok(ApiResponse.Ok(message));
    }

    /// <summary>
    /// Return a successful response without data
    /// </summary>
    protected ActionResult<ApiResponse> Success()
    {
        return Ok(ApiResponse.Ok());
    }

    /// <summary>
    /// Return a paginated response
    /// </summary>
    protected ActionResult<PaginatedResponse<T>> Paginated<T>(IEnumerable<T> data, int totalCount, int page, int pageSize, string? message = null)
    {
        return Ok(PaginatedResponse<T>.Ok(data, totalCount, page, pageSize, message));
    }

    /// <summary>
    /// Return a bad request error response
    /// </summary>
    protected ActionResult<ApiErrorResponse> BadRequestError(string message, string? errorCode = null)
    {
        var error = ApiErrorResponse.BadRequest(message, errorCode);
        return BadRequest(error);
    }

    /// <summary>
    /// Return an unauthorized error response
    /// </summary>
    protected ActionResult<ApiErrorResponse> UnauthorizedError(string message = "Unauthorized access", string? errorCode = null)
    {
        var error = ApiErrorResponse.Unauthorized(message, errorCode);
        return Unauthorized(error);
    }

    /// <summary>
    /// Return a forbidden error response
    /// </summary>
    protected ActionResult<ApiErrorResponse> ForbiddenError(string message = "Access forbidden", string? errorCode = null)
    {
        var error = ApiErrorResponse.Forbidden(message, errorCode);
        return StatusCode(403, error);
    }

    /// <summary>
    /// Return a not found error response
    /// </summary>
    protected ActionResult<ApiErrorResponse> NotFoundError(string message = "Resource not found", string? errorCode = null)
    {
        var error = ApiErrorResponse.NotFound(message, errorCode);
        return NotFound(error);
    }

    /// <summary>
    /// Return a conflict error response
    /// </summary>
    protected ActionResult<ApiErrorResponse> ConflictError(string message, string? errorCode = null)
    {
        var error = ApiErrorResponse.Conflict(message, errorCode);
        return Conflict(error);
    }

    /// <summary>
    /// Return an internal server error response
    /// </summary>
    protected ActionResult<ApiErrorResponse> InternalServerError(string message = "An internal server error occurred", string? errorCode = null)
    {
        var error = ApiErrorResponse.InternalServerError(message, errorCode);
        return StatusCode(500, error);
    }

    /// <summary>
    /// Return a validation error response from ModelState
    /// </summary>
    protected ActionResult<ApiErrorResponse> ValidationError(string message = "Validation failed")
    {
        var validationErrors = ModelState
            .Where(x => x.Value?.Errors.Count > 0)
            .ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
            );

        var error = ApiErrorResponse.ValidationError(message, validationErrors);
        return BadRequest(error);
    }

    /// <summary>
    /// Return a validation error response with custom validation errors
    /// </summary>
    protected ActionResult<ApiErrorResponse> ValidationError(string message, Dictionary<string, string[]> validationErrors)
    {
        var error = ApiErrorResponse.ValidationError(message, validationErrors);
        return BadRequest(error);
    }

    /// <summary>
    /// Return a generic validation error response from ModelState
    /// </summary>
    protected ActionResult<ApiResponse<T>> ValidationError<T>(string message = "Validation failed")
    {
        var validationErrors = ModelState
            .Where(x => x.Value?.Errors.Count > 0)
            .ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
            );

        var error = ApiErrorResponse.ValidationError(message, validationErrors);
        return StatusCode(error.StatusCode, ApiResponse<T>.Error(error.ErrorCode ?? "VALIDATION_ERROR", error.Message));
    }

    /// <summary>
    /// Handle common exceptions and return appropriate error responses
    /// </summary>
    protected ActionResult<ApiErrorResponse> HandleException(Exception ex, string? customMessage = null)
    {
        return ex switch
        {
            UnauthorizedAccessException => UnauthorizedError(customMessage ?? ex.Message, "UNAUTHORIZED"),
            InvalidOperationException => BadRequestError(customMessage ?? ex.Message, "INVALID_OPERATION"),
            ArgumentException => BadRequestError(customMessage ?? ex.Message, "INVALID_ARGUMENT"),
            KeyNotFoundException => NotFoundError(customMessage ?? ex.Message, "NOT_FOUND"),
            _ => InternalServerError(customMessage ?? "An unexpected error occurred", "INTERNAL_ERROR")
        };
    }

    /// <summary>
    /// Execute an async operation and handle common exceptions
    /// </summary>
    protected async Task<ActionResult<ApiResponse<T>>> ExecuteAsync<T>(Func<Task<T>> action, string errorMessage = "An error occurred")
    {
        try
        {
            var result = await action();
            return Success(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            var error = ApiErrorResponse.Unauthorized(ex.Message, "UNAUTHORIZED");
            return StatusCode(error.StatusCode, ApiResponse<T>.Error(error.ErrorCode ?? "ERROR", error.Message));
        }
        catch (KeyNotFoundException ex)
        {
            var error = ApiErrorResponse.NotFound(ex.Message, "NOT_FOUND");
            return StatusCode(error.StatusCode, ApiResponse<T>.Error(error.ErrorCode ?? "ERROR", error.Message));
        }
        catch (ArgumentException ex)
        {
            var error = ApiErrorResponse.BadRequest(ex.Message, "INVALID_ARGUMENT");
            return StatusCode(error.StatusCode, ApiResponse<T>.Error(error.ErrorCode ?? "ERROR", error.Message));
        }
        catch (InvalidOperationException ex)
        {
            var error = ApiErrorResponse.BadRequest(ex.Message, "INVALID_OPERATION");
            return StatusCode(error.StatusCode, ApiResponse<T>.Error(error.ErrorCode ?? "ERROR", error.Message));
        }
        catch (Exception ex)
        {
            var error = ApiErrorResponse.InternalServerError($"{errorMessage}: {ex.Message}", "INTERNAL_ERROR");
            return StatusCode(error.StatusCode, ApiResponse<T>.Error(error.ErrorCode ?? "ERROR", error.Message));
        }
    }

    /// <summary>
    /// Get the current user ID from JWT token claims
    /// </summary>
    /// <returns>User ID if found, null otherwise</returns>
    protected int? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst("userId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
        {
            return null;
        }
        return userId;
    }

    /// <summary>
    /// Get the current username from JWT token claims
    /// </summary>
    /// <returns>Username if found, null otherwise</returns>
    protected string? GetCurrentUsername()
    {
        return User.FindFirst("username")?.Value ?? User.FindFirst(ClaimTypes.Name)?.Value;
    }

    /// <summary>
    /// Execute an async operation without return value and handle common exceptions
    /// </summary>
    protected async Task<ActionResult<ApiResponse>> ExecuteAsync(Func<Task> operation, string successMessage = "Operation completed successfully", string? errorMessage = null)
    {
        try
        {
            await operation();
            return Success(successMessage);
        }
        catch (Exception ex)
        {
            var error = ex switch
            {
                UnauthorizedAccessException => ApiErrorResponse.Unauthorized(errorMessage ?? ex.Message, "UNAUTHORIZED"),
                InvalidOperationException => ApiErrorResponse.BadRequest(errorMessage ?? ex.Message, "INVALID_OPERATION"),
                ArgumentException => ApiErrorResponse.BadRequest(errorMessage ?? ex.Message, "INVALID_ARGUMENT"),
                KeyNotFoundException => ApiErrorResponse.NotFound(errorMessage ?? ex.Message, "NOT_FOUND"),
                _ => ApiErrorResponse.InternalServerError(errorMessage ?? "An unexpected error occurred", "INTERNAL_ERROR")
            };
            
            return StatusCode(error.StatusCode, ApiResponse.Error(error.ErrorCode ?? "ERROR", error.Message));
        }
    }

    /// <summary>
    /// Execute an async operation that returns a paginated result
    /// </summary>
    protected async Task<ActionResult<PaginatedResponse<T>>> ExecutePaginatedAsync<T>(
        Func<Task<(IEnumerable<T> data, int totalCount)>> operation,
        int page,
        int pageSize,
        string? errorMessage = null)
    {
        try
        {
            var (data, totalCount) = await operation();
            return Paginated(data, totalCount, page, pageSize);
        }
        catch (Exception ex)
        {
            var error = ex switch
            {
                UnauthorizedAccessException => ApiErrorResponse.Unauthorized(errorMessage ?? ex.Message, "UNAUTHORIZED"),
                InvalidOperationException => ApiErrorResponse.BadRequest(errorMessage ?? ex.Message, "INVALID_OPERATION"),
                ArgumentException => ApiErrorResponse.BadRequest(errorMessage ?? ex.Message, "INVALID_ARGUMENT"),
                KeyNotFoundException => ApiErrorResponse.NotFound(errorMessage ?? ex.Message, "NOT_FOUND"),
                _ => ApiErrorResponse.InternalServerError(errorMessage ?? "An unexpected error occurred", "INTERNAL_ERROR")
            };
            
            return StatusCode(error.StatusCode, PaginatedResponse<T>.Error(error.ErrorCode ?? "ERROR", error.Message));
        }
    }
}