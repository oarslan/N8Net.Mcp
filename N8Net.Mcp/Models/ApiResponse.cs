namespace N8Net.Mcp.Models;

public class ApiResponse
{
    public bool Success { get; set; }
    public string? Data { get; set; }
    public ApiError? Error { get; set; }

    public static ApiResponse FromSuccess(string data)
    {
        return new ApiResponse
        {
            Success = true,
            Data = data,
            Error = null
        };
    }

    public static ApiResponse FromError(int statusCode, string message, string? details = null)
    {
        return new ApiResponse
        {
            Success = false,
            Data = null,
            Error = new ApiError
            {
                StatusCode = statusCode,
                Message = message,
                Details = details
            }
        };
    }

    public static ApiResponse FromException(Exception ex, string? context = null)
    {
        return new ApiResponse
        {
            Success = false,
            Data = null,
            Error = new ApiError
            {
                StatusCode = 500,
                Message = ex.Message,
                Details = context != null ? $"{context}: {ex.GetType().Name}" : ex.GetType().Name
            }
        };
    }
}

public class ApiError
{
    public int StatusCode { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Details { get; set; }
}
