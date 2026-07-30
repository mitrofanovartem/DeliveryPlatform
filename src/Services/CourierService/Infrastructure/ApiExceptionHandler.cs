using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DeliveryPlatform.CourierService.Infrastructure;

public sealed class ApiExceptionHandler(
    ILogger<ApiExceptionHandler> logger
) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        var isUniqueViolation =
            exception is DbUpdateException
            {
                InnerException: PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation
                }
            };
        var status = isUniqueViolation
            ? StatusCodes.Status409Conflict
            : StatusCodes.Status500InternalServerError;

        logger.Log(
            status == StatusCodes.Status500InternalServerError
                ? LogLevel.Error
                : LogLevel.Warning,
            exception,
            "Courier request failed with status {StatusCode}",
            status
        );
        await Results.Problem(
            statusCode: status,
            title: isUniqueViolation
                ? "A courier with this phone or delivery reservation already exists"
                : "An unexpected error occurred"
        ).ExecuteAsync(context);
        return true;
    }
}
