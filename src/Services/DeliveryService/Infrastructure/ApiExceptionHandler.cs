using Microsoft.AspNetCore.Diagnostics;

namespace DeliveryPlatform.DeliveryService.Infrastructure;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var status = exception switch
        {
            KeyNotFoundException => StatusCodes.Status404NotFound,
            InvalidOperationException => StatusCodes.Status409Conflict,
            HttpRequestException => StatusCodes.Status502BadGateway,
            _ => StatusCodes.Status500InternalServerError
        };
        logger.LogError(exception, "Request failed with status {StatusCode}", status);
        await Results.Problem(
            statusCode: status,
            title: exception.Message
        ).ExecuteAsync(context);
        return true;
    }
}
