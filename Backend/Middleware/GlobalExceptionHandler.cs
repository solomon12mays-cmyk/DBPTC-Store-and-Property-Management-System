using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Exceptions;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, message) = exception switch
        {
            ResourceNotFoundException ex => (StatusCodes.Status404NotFound, "Not Found", ex.Message),
            BusinessRuleException ex => (StatusCodes.Status422UnprocessableEntity, "Unprocessable Entity", ex.Message),
            ConflictException ex => (StatusCodes.Status409Conflict, "Conflict", ex.Message),
            UnauthorizedActionException ex => (StatusCodes.Status403Forbidden, "Forbidden", ex.Message),
            AuthenticationFailedException ex => (StatusCodes.Status401Unauthorized, "Unauthorized", ex.Message),
            SystemLockedException ex => (StatusCodes.Status423Locked, "Locked", ex.Message),
            DbUpdateException => (StatusCodes.Status409Conflict, "Conflict", "Operation violates database integrity constraints"),
            _ => (StatusCodes.Status500InternalServerError, "Internal Server Error", "An unexpected internal error occurred")
        };

        if (statusCode >= 500)
        {
            logger.LogError(exception, "Unhandled exception at {Path}", httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning("Request error ({StatusCode}) at {Path}: {Message}", statusCode, httpContext.Request.Path, message);
        }

        var error = new ApiError(
            DateTimeOffset.UtcNow,
            statusCode,
            title,
            message,
            httpContext.Request.Path);

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(error, cancellationToken);
        return true;
    }
}
