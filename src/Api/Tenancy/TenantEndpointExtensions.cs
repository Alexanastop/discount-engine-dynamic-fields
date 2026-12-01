using Microsoft.OpenApi;

namespace Api.Tenancy;

public static class TenantEndpointExtensions
{
    /// <summary>
    /// Requires a valid tenant on every endpoint of the group: the filter enforces it, and the OpenAPI
    /// document declares the header and its two failures (400 invalid, 403 unknown or inactive).
    /// All of it lives here so it can't drift apart.
    /// </summary>
    /// <remarks>
    /// The filter reads the header itself, so the endpoint metadata doesn't know about it;
    /// without the transformer, clients generated from the document wouldn't send it.
    /// </remarks>
    public static RouteGroupBuilder RequireTenantHeader(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        group.AddEndpointFilter<TenantHeaderFilter>();
        group.ProducesProblem(StatusCodes.Status400BadRequest);
        group.ProducesProblem(StatusCodes.Status403Forbidden);
        group.AddOpenApiOperationTransformer((operation, _, _) =>
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = TenantHeaderFilter.HeaderName,
                In = ParameterLocation.Header,
                Required = true,
                Description = "The tenant the request belongs to.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uuid" },
            });
            return Task.CompletedTask;
        });

        return group;
    }
}
