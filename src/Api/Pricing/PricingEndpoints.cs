using Api.Tenancy;
using Infrastructure.Tenancy;
using Microsoft.AspNetCore.Http.HttpResults;
using Pricing.Application.Queries.CalculateDiscounts;

namespace Api.Pricing;

public static class PricingEndpoints
{
    /// <summary>
    /// Maps the pricing endpoints. They all need a tenant, so the tenant requirement is on the group:
    /// the filter that enforces the header and its declaration in the OpenAPI document.
    /// </summary>
    public static IEndpointRouteBuilder MapPricingEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var pricing = app.MapGroup("/api/pricing")
            .WithTags("Pricing")
            .RequireTenantHeader()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        pricing.MapPost("/discounts/calculate", CalculateDiscountsAsync)
            .WithName("CalculateDiscounts")
            .WithSummary("Applies the customer's price list, promotion and coupon discounts, in that order.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return app;
    }

    // Thin on purpose: map the request, call the handler, map the result.
    private static async Task<Ok<CalculateDiscountsResponse>> CalculateDiscountsAsync(
        CalculateDiscountsRequest request,
        ITenantContext tenant,
        CalculateDiscountsHandler handler,
        CancellationToken cancellationToken)
    {
        var breakdown = await handler.HandleAsync(request.ToQuery(tenant.TenantId), cancellationToken);
        return TypedResults.Ok(CalculateDiscountsResponse.From(breakdown));
    }
}
