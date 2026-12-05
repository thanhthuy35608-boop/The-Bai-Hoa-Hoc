using System.Text.Json;
using ChemistryCardGame.Contracts;

namespace ChemistryCardGame.WebApi.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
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
        catch (ChemistryGameException ex)
        {
            _logger.LogWarning("Domain error [{Code}]: {Message}", ex.ErrorCode, ex.Message);
            await WriteErrorAsync(context, ex.HttpStatusCode, ex.ErrorCode, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled server exception");
            await WriteErrorAsync(context, 500, "INTERNAL_SERVER_ERROR", "Đã xảy ra lỗi hệ thống không mong muốn. Vui lòng thử lại.");
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, string errorCode, string message)
    {
        if (context.Response.HasStarted)
            return;

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        var payload = JsonSerializer.Serialize(new { errorCode, message });
        await context.Response.WriteAsync(payload);
    }
}
