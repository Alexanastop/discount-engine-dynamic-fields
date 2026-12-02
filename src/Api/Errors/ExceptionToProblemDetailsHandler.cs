using CustomerFields.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using CustomerFieldsDomainException = CustomerFields.Domain.Exceptions.DomainException;
using PricingDomainException = Pricing.Domain.Exceptions.DomainException;

namespace Api.Errors;

/// <summary>
/// Turns exceptions into ProblemDetails responses:
/// a broken business rule (each bounded context's <c>DomainException</c>) is a 422 with its message,
/// a conflict with the current state (<see cref="ConflictException"/>) is a 409 with its message,
/// a malformed request (for example invalid JSON) is a 400,
/// and anything else is left to the default handler, which returns a 500 without details.
/// </summary>
/// <remarks>
/// The messages are safe to return: they name fields, options and rules, never a customer's value.
/// </remarks>
public sealed partial class ExceptionToProblemDetailsHandler(
    IProblemDetailsService problemDetails,
    ILogger<ExceptionToProblemDetailsHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        switch (exception)
        {
            case PricingDomainException pricing:
                // Usually a configuration problem, for example a price list discount in another currency:
                // worth a warning, with the stack trace.
                LogPricingRuleBroken(logger, pricing.GetType().Name, pricing);
                return await WriteAsync(StatusCodes.Status422UnprocessableEntity, "The request breaks a pricing rule.", pricing.Message);

            case CustomerFieldsDomainException customerFields:
                // Usually the client's input, for example a text sent to a dropdown: no stack trace needed
                LogCustomerFieldRuleBroken(logger, customerFields.Message);
                return await WriteAsync(StatusCodes.Status422UnprocessableEntity, "The request breaks a customer field rule.", customerFields.Message);

            case ConflictException conflict:
                // Two requests at the same time; the client can reload and retry
                LogConflict(logger, conflict.Message);
                return await WriteAsync(StatusCodes.Status409Conflict, "The request conflicts with the current state.", conflict.Message);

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
    private static partial void LogPricingRuleBroken(ILogger logger, string exceptionType, Exception exception);

    [LoggerMessage(EventId = 2, Level = LogLevel.Debug, Message = "Malformed request ({StatusCode}): {Reason}")]
    private static partial void LogMalformedRequest(ILogger logger, int statusCode, string reason);

    [LoggerMessage(EventId = 3, Level = LogLevel.Information, Message = "Request broke a customer field rule: {Reason}")]
    private static partial void LogCustomerFieldRuleBroken(ILogger logger, string reason);

    [LoggerMessage(EventId = 4, Level = LogLevel.Information, Message = "Request conflicted with the current state: {Reason}")]
    private static partial void LogConflict(ILogger logger, string reason);
}
