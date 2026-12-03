using Infrastructure.Tenancy;

namespace Api.Tenancy;

/// <summary>
/// Reads the tenant from the <c>X-Tenant-Id</c> header, checks it against the directory of tenants and
/// sets it for the request, before the endpoint runs. A missing or invalid header is a 400; an unknown
/// or suspended tenant is a 403. So no query of either context ever runs without a valid tenant.
/// </summary>
/// <remarks>
/// Assumption: in production the tenant would come from a claim of the authenticated user (a JWT),
/// not from a header the client can choose. Only this filter would change.
/// <c>AddEndpointFilter&lt;T&gt;</c> creates the filter for every request, from the request's services,
/// so scoped services can come through the constructor.
/// </remarks>
public sealed partial class TenantHeaderFilter(
    ITenantDirectory directory,
    TenantContext tenantContext,
    ILogger<TenantHeaderFilter> logger) : IEndpointFilter
{
    public const string HeaderName = "X-Tenant-Id";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var httpContext = context.HttpContext;
        var header = httpContext.Request.Headers[HeaderName];
        if (header.Count != 1 || !Guid.TryParse(header[0], out var tenantId) || tenantId == Guid.Empty)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Missing or invalid tenant.",
                detail: $"Send the tenant id as a non-empty GUID in the {HeaderName} header.");
        }

        // Without this check an unknown tenant would get a 200 with no discounts: a silently wrong price.
        // Unknown and suspended get the same answer, so the response doesn't reveal which tenants exist;
        // the log keeps the id, so a misconfigured client or someone trying ids shows up on our side.
        if (!await directory.IsActiveAsync(tenantId, httpContext.RequestAborted))
        {
            LogRejectedTenant(logger, tenantId);
            return TypedResults.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Unknown or inactive tenant.",
                detail: $"The tenant in the {HeaderName} header can't use this service.");
        }

        tenantContext.SetTenant(tenantId);
        return await next(context);
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "Rejected a request for unknown or inactive tenant {TenantId}")]
    private static partial void LogRejectedTenant(ILogger logger, Guid tenantId);
}
