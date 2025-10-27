using System.Text.Json.Serialization;

namespace OKX.Cosmos.Shared.DTOs;

/// <summary>
/// Standard API response wrapper for successful operations
/// </summary>
/// <typeparam name="T">Type of the response data</typeparam>
public class ApiResponse<T>
{
    /// <summary>
    /// Indicates if the operation was successful
    /// </summary>
    public bool Success { get; set; } = true;

    /// <summary>
    /// The response data
    /// </summary>
    public T? Data { get; set; }

    /// <summary>
    /// Optional success message
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// Timestamp of the response
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Create a successful response with data
    /// </summary>
    public static ApiResponse<T> Ok(T data, string? message = null)
    {
        return new ApiResponse<T>
        {
            Success = true,
            Data = data,
            Message = message
        };
    }

    /// <summary>
    /// Create a successful response with just a message
    /// </summary>
    public static ApiResponse<T> Ok(string message)
    {
        return new ApiResponse<T>
        {
            Success = true,
            Message = message
        };
    }

    /// <summary>
    /// Create an error response
    /// </summary>
    public static ApiResponse<T> Error(string errorCode, string message)
    {
        return new ApiResponse<T>
        {
            Success = false,
            Message = message
        };
    }
}

/// <summary>
/// Standard API response wrapper for operations without data
/// </summary>
public class ApiResponse : ApiResponse<object>
{
    /// <summary>
    /// Create a successful response with just a message
    /// </summary>
    public static new ApiResponse Ok(string message)
    {
        return new ApiResponse
        {
            Success = true,
            Message = message
        };
    }

    /// <summary>
    /// Create a successful response without data or message
    /// </summary>
    public static ApiResponse Ok()
    {
        return new ApiResponse
        {
            Success = true
        };
    }

    /// <summary>
    /// Create an error response
    /// </summary>
    public static new ApiResponse Error(string errorCode, string message)
    {
        return new ApiResponse
        {
            Success = false,
            Message = message
        };
    }
}

/// <summary>
/// Standard API error response
/// </summary>
public class ApiErrorResponse
{
    /// <summary>
    /// Always false for error responses
    /// </summary>
    public bool Success { get; set; } = false;

    /// <summary>
    /// Error message for the user
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Error code for programmatic handling
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>
    /// HTTP status code
    /// </summary>
    public int StatusCode { get; set; }

    /// <summary>
    /// Detailed error information (only in development)
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Details { get; set; }

    /// <summary>
    /// Timestamp of the error
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Validation errors for form submissions
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, string[]>? ValidationErrors { get; set; }

    /// <summary>
    /// Create a bad request error response
    /// </summary>
    public static ApiErrorResponse BadRequest(string message, string? errorCode = null)
    {
        return new ApiErrorResponse
        {
            Message = message,
            ErrorCode = errorCode,
            StatusCode = 400
        };
    }

    /// <summary>
    /// Create an unauthorized error response
    /// </summary>
    public static ApiErrorResponse Unauthorized(string message = "Unauthorized access", string? errorCode = null)
    {
        return new ApiErrorResponse
        {
            Message = message,
            ErrorCode = errorCode,
            StatusCode = 401
        };
    }

    /// <summary>
    /// Create a forbidden error response
    /// </summary>
    public static ApiErrorResponse Forbidden(string message = "Access forbidden", string? errorCode = null)
    {
        return new ApiErrorResponse
        {
            Message = message,
            ErrorCode = errorCode,
            StatusCode = 403
        };
    }

    /// <summary>
    /// Create a not found error response
    /// </summary>
    public static ApiErrorResponse NotFound(string message = "Resource not found", string? errorCode = null)
    {
        return new ApiErrorResponse
        {
            Message = message,
            ErrorCode = errorCode,
            StatusCode = 404
        };
    }

    /// <summary>
    /// Create a conflict error response
    /// </summary>
    public static ApiErrorResponse Conflict(string message, string? errorCode = null)
    {
        return new ApiErrorResponse
        {
            Message = message,
            ErrorCode = errorCode,
            StatusCode = 409
        };
    }

    /// <summary>
    /// Create an internal server error response
    /// </summary>
    public static ApiErrorResponse InternalServerError(string message = "An internal server error occurred", string? errorCode = null)
    {
        return new ApiErrorResponse
        {
            Message = message,
            ErrorCode = errorCode,
            StatusCode = 500
        };
    }

    /// <summary>
    /// Create a validation error response
    /// </summary>
    public static ApiErrorResponse ValidationError(string message, Dictionary<string, string[]> validationErrors)
    {
        return new ApiErrorResponse
        {
            Message = message,
            ErrorCode = "VALIDATION_ERROR",
            StatusCode = 400,
            ValidationErrors = validationErrors
        };
    }
}

/// <summary>
/// Paginated response wrapper
/// </summary>
/// <typeparam name="T">Type of the items in the collection</typeparam>
public class PaginatedResponse<T>
{
    /// <summary>
    /// Indicates if the operation was successful
    /// </summary>
    public bool Success { get; set; } = true;

    /// <summary>
    /// The paginated data
    /// </summary>
    public IEnumerable<T> Data { get; set; } = new List<T>();

    /// <summary>
    /// Pagination metadata
    /// </summary>
    public PaginationMetadata Pagination { get; set; } = new();

    /// <summary>
    /// Optional message
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// Timestamp of the response
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Create a paginated response
    /// </summary>
    public static PaginatedResponse<T> Ok(IEnumerable<T> data, int totalCount, int page, int pageSize, string? message = null)
    {
        return new PaginatedResponse<T>
        {
            Success = true,
            Data = data,
            Message = message,
            Pagination = new PaginationMetadata
            {
                CurrentPage = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            }
        };
    }

    /// <summary>
    /// Create an error paginated response
    /// </summary>
    public static PaginatedResponse<T> Error(string error, string? message = null)
    {
        return new PaginatedResponse<T>
        {
            Success = false,
            Data = new List<T>(),
            Message = message ?? error,
            Pagination = new PaginationMetadata()
        };
    }
}

/// <summary>
/// Pagination metadata
/// </summary>
public class PaginationMetadata
{
    /// <summary>
    /// Current page number (1-based)
    /// </summary>
    public int CurrentPage { get; set; }

    /// <summary>
    /// Number of items per page
    /// </summary>
    public int PageSize { get; set; }

    /// <summary>
    /// Total number of items
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// Total number of pages
    /// </summary>
    public int TotalPages { get; set; }

    /// <summary>
    /// Whether there is a previous page
    /// </summary>
    public bool HasPrevious => CurrentPage > 1;

    /// <summary>
    /// Whether there is a next page
    /// </summary>
    public bool HasNext => CurrentPage < TotalPages;
}