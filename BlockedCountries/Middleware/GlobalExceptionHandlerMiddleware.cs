using BlockedCountries.Models;
using System.Net;
using System.Text.Json;

namespace BlockedCountries.Middleware;
public class GlobalExceptionHandlerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;

    public GlobalExceptionHandlerMiddleware(RequestDelegate next, ILogger<GlobalExceptionHandlerMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var traceId = context.TraceIdentifier;

        var errorResponse = exception switch
        {
            ArgumentNullException => new ErrorResponse
            {
                Status = (int)HttpStatusCode.BadRequest,
                Message = "One or more required arguments were null",
                Details = exception.Message,
                TraceId = traceId
            },
            ArgumentException => new ErrorResponse
            {
                Status = (int)HttpStatusCode.BadRequest,
                Message = "Invalid argument provided",
                Details = exception.Message,
                TraceId = traceId
            },
            InvalidOperationException => new ErrorResponse
            {
                Status = (int)HttpStatusCode.BadRequest,
                Message = "Invalid operation",
                Details = exception.Message,
                TraceId = traceId
            },
            HttpRequestException httpEx => new ErrorResponse
            {
                Status = (int)(httpEx.StatusCode ?? HttpStatusCode.ServiceUnavailable),
                Message = "Error communicating with external service",
                Details = "Third-party API call failed. Please try again later.",
                TraceId = traceId
            },
            TimeoutException => new ErrorResponse
            {
                Status = (int)HttpStatusCode.GatewayTimeout,
                Message = "Request timeout",
                Details = "The request took too long to complete. Please try again.",
                TraceId = traceId
            },
            TaskCanceledException => new ErrorResponse
            {
                Status = (int)HttpStatusCode.RequestTimeout,
                Message = "Request was cancelled",
                Details = "The request was cancelled. Please try again.",
                TraceId = traceId
            },
            _ => new ErrorResponse
            {
                Status = (int)HttpStatusCode.InternalServerError,
                Message = "An unexpected error occurred",
                Details = "An internal server error occurred. Please contact support if the problem persists.",
                TraceId = traceId
            }
        };

        context.Response.StatusCode = errorResponse.Status;

        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var json = JsonSerializer.Serialize(errorResponse, options);
        
        return context.Response.WriteAsync(json);
    }
}

public static class GlobalExceptionHandlerMiddlewareExtensions
{
    public static IApplicationBuilder UseGlobalExceptionHandler(this IApplicationBuilder app)
    {
        return app.UseMiddleware<GlobalExceptionHandlerMiddleware>();
    }
}
