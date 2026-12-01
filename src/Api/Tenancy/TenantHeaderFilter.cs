using Infrastructure.Tenancy;

namespace Api.Tenancy;

/// <summary>
/// Reads the tenant from the <c>X-Tenant-Id</c> header and sets it for the request, before the endpoint
/// runs. A missing or invalid header is a 400, so no query ever runs without a tenant.
/// </summary>
/// <remarks>
/// Assumption: in production the tenant would come from a claim of the authenticated user (a JWT),
/// not from a header the client can choose. Only this filter would change.
/// The filter is created once per endpoint, so it takes the scoped <see cref="TenantContext"/> from the
/// request's services, never from its constructor.
/// </remarks>
public sealed class TenantHeaderFilter : IEndpointFilter
{
    public const string HeaderName = "X-Tenant-Id";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var header = context.HttpContext.Request.Headers[HeaderName];
        if (header.Count != 1 || !Guid.TryParse(header[0], out var tenantId) || tenantId == Guid.Empty)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Missing or invalid tenant.",
                detail: $"Send the tenant id as a non-empty GUID in the {HeaderName} header.");
        }

        context.HttpContext.RequestServices.GetRequiredService<TenantContext>().SetTenant(tenantId);
        return await next(context);
    }
}
