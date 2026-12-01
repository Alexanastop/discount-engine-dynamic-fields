using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Pricing.Domain.Exceptions;

namespace Api.Errors;

/// <summary>
/// Turns exceptions into ProblemDetails responses:
/// a broken business rule (<see cref="DomainException"/>) is a 422 with its message,
/// a malformed request (for example invalid JSON) is a 400,
/// and anything else is left to the default handler, which returns a 500 without details.
/// </summary>
public sealed partial class ExceptionToProblemDetailsHandler(
    IProblemDetailsService problemDetails,
    ILogger<ExceptionToProblemDetailsHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        switch (exception)
        {
            case DomainException domain:
                // Usually a configuration problem, for example a price list discount in another currency:
                // worth a warning, with the stack trace.
                LogDomainRuleBroken(logger, domain.GetType().Name, domain);
                return await WriteAsync(StatusCodes.Status422UnprocessableEntity, "The request breaks a pricing rule.", domain.Message);

            case BadHttpRequestException badRequest:
                // A client error, so Debug and no stack trace. The framework throws it only where
                // RouteHandlerOptions.ThrowOnBadRequest is on (Development by default); elsewhere it returns
                // the 400 itself, and UseStatusCodePages writes the body with the title "Bad Request".
                LogMalformedRequest(logger, badRequest.StatusCode, badRequest.Message);
                return await WriteAsync(badRequest.StatusCode, "The request is malformed.", detail: null);

            default:
                return false;
        }

        ValueTask<bool> WriteAsync(int status, string title, string? detail)
        {
            httpContext.Response.StatusCode = status;
            return problemDetails.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                Exception = exception,
                ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = detail },
            });
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "Request broke a pricing rule: {ExceptionType}")]
    private static partial void LogDomainRuleBroken(ILogger logger, string exceptionType, Exception exception);

    [LoggerMessage(EventId = 2, Level = LogLevel.Debug, Message = "Malformed request ({StatusCode}): {Reason}")]
    private static partial void LogMalformedRequest(ILogger logger, int statusCode, string reason);
}
