using Api.Tenancy;
using CustomerFields.Application.Commands.CreateCustomerField;
using CustomerFields.Application.Commands.DeactivateCustomerField;
using CustomerFields.Application.Commands.DeactivateFieldOption;
using CustomerFields.Application.Commands.SetCustomerFieldValue;
using CustomerFields.Application.Interfaces;
using CustomerFields.Application.Queries;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.CustomerFields;

/// <summary>
/// The customer fields endpoints, in two groups: the field definitions, and the fields on one customer's
/// profile. Both need a tenant. The application's DTOs are the responses: they are already flat read models,
/// unlike the pricing domain's types, which needed their own response type.
/// </summary>
/// <remarks>
/// Thin on purpose: bind the request, call a handler or the read side, map the outcome. Not found is a
/// null or false from the application (404); broken rules (422) and conflicts (409) are exceptions that
/// <see cref="Errors.ExceptionToProblemDetailsHandler"/> turns into ProblemDetails.
/// <para>
/// The names of <c>FieldType</c> ("Textbox", "Dropdown") are part of the contract, as the brief's own terms.
/// If the API ever needs names that differ from the domain's, it gets its own enum and a mapping here.
/// </para>
/// </remarks>
public static class CustomerFieldsEndpoints
{
    // Names the endpoint that a new field's Location points to
    private const string GetFieldRoute = "GetCustomerField";

    public static IEndpointRouteBuilder MapCustomerFieldsEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var fields = app.MapGroup("/api/customer-fields")
            .WithTags("Customer fields")
            .RequireTenantHeader();

        fields.MapGet(string.Empty, ListFieldsAsync)
            .WithName("ListCustomerFields")
            .WithSummary("Every field of the tenant, active or not, by name, with its options in display order.");

        fields.MapGet("/{fieldId:guid}", GetFieldAsync)
            .WithName(GetFieldRoute)
            .WithSummary("One field, with its options in display order.");

        fields.MapPost(string.Empty, CreateFieldAsync)
            .WithName("CreateCustomerField")
            .WithSummary("Adds a textbox or a dropdown to every customer's profile.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        fields.MapPost("/{fieldId:guid}/deactivate", DeactivateFieldAsync)
            .WithName("DeactivateCustomerField")
            .WithSummary("Stops the field from accepting changes; its values and their history stay. Repeating it changes nothing.")
            .ProducesProblem(StatusCodes.Status409Conflict);

        fields.MapPost("/{fieldId:guid}/options/{optionId:guid}/deactivate", DeactivateOptionAsync)
            .WithName("DeactivateFieldOption")
            .WithSummary("Stops offering one option of a dropdown; customers who have it keep it. Repeating it changes nothing.")
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        var profile = app.MapGroup("/api/customers/{customerId:guid}/fields")
            .WithTags("Customer profile")
            .RequireTenantHeader()
            .AddEndpointFilter(RejectEmptyCustomerIdAsync)
            .ProducesValidationProblem();

        profile.MapGet(string.Empty, GetProfileAsync)
            .WithName("GetCustomerProfile")
            .WithSummary("The customer's value in every active field, by name. A customer with no values gets every field empty.");

        profile.MapPut("/{fieldId:guid}", SetValueAsync)
            .WithName("SetCustomerFieldValue")
            .WithSummary("Sets the customer's value: a text for a textbox, an option for a dropdown. Without either it's a 400: clearing is a DELETE. Records the transition and its time.")
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        profile.MapDelete("/{fieldId:guid}", ClearValueAsync)
            .WithName("ClearCustomerFieldValue")
            .WithSummary("Clears the customer's value and records the transition and its time. Clearing a value that is already empty changes nothing.")
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        profile.MapGet("/{fieldId:guid}/history", GetHistoryAsync)
            .WithName("GetCustomerFieldHistory")
            .WithSummary("Every transition of the customer's value in the field, oldest first, with the time of each.");

        return app;
    }

    private static async Task<Ok<IReadOnlyList<CustomerFieldDto>>> ListFieldsAsync(
        ICustomerFieldQueries queries, CancellationToken cancellationToken) =>
        TypedResults.Ok(await queries.ListFieldsAsync(cancellationToken));

    private static async Task<Results<Ok<CustomerFieldDto>, NotFound>> GetFieldAsync(
        Guid fieldId, ICustomerFieldQueries queries, CancellationToken cancellationToken) =>
        await queries.GetFieldAsync(fieldId, cancellationToken) is { } field ? TypedResults.Ok(field) : TypedResults.NotFound();

    // The Location comes from the GET endpoint itself, so it follows the route and any path prefix in front
    // of the Api, instead of repeating the path in a string
    private static async Task<CreatedAtRoute<CustomerFieldDto>> CreateFieldAsync(
        CreateCustomerFieldRequest request, CreateCustomerFieldHandler handler, CancellationToken cancellationToken)
    {
        var field = await handler.HandleAsync(request.ToCommand(), cancellationToken);
        return TypedResults.CreatedAtRoute(field, GetFieldRoute, new { fieldId = field.Id });
    }

    private static async Task<Results<NoContent, NotFound>> DeactivateFieldAsync(
        Guid fieldId, DeactivateCustomerFieldHandler handler, CancellationToken cancellationToken) =>
        await handler.HandleAsync(new DeactivateCustomerFieldCommand(fieldId), cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();

    private static async Task<Results<NoContent, NotFound>> DeactivateOptionAsync(
        Guid fieldId, Guid optionId, DeactivateFieldOptionHandler handler, CancellationToken cancellationToken) =>
        await handler.HandleAsync(new DeactivateFieldOptionCommand(fieldId, optionId), cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();

    private static async Task<Ok<IReadOnlyList<ProfileFieldDto>>> GetProfileAsync(
        Guid customerId, ICustomerFieldQueries queries, CancellationToken cancellationToken) =>
        TypedResults.Ok(await queries.GetProfileAsync(customerId, cancellationToken));

    private static async Task<Results<Ok<SetCustomerFieldValueResult>, NotFound>> SetValueAsync(
        Guid customerId,
        Guid fieldId,
        SetCustomerFieldValueRequest request,
        SetCustomerFieldValueHandler handler,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(request.ToCommand(customerId, fieldId), cancellationToken) is { } result
            ? TypedResults.Ok(result)
            : TypedResults.NotFound();

    // The same command with neither a text nor an option: the domain's "no value". A 200 with the transition,
    // like the PUT, because the time of the change is part of the history the client may show.
    private static async Task<Results<Ok<SetCustomerFieldValueResult>, NotFound>> ClearValueAsync(
        Guid customerId, Guid fieldId, SetCustomerFieldValueHandler handler, CancellationToken cancellationToken) =>
        await handler.HandleAsync(new SetCustomerFieldValueCommand(customerId, fieldId, Text: null, OptionId: null), cancellationToken) is { } result
            ? TypedResults.Ok(result)
            : TypedResults.NotFound();

    private static async Task<Results<Ok<IReadOnlyList<ValueChangeDto>>, NotFound>> GetHistoryAsync(
        Guid customerId, Guid fieldId, ICustomerFieldQueries queries, CancellationToken cancellationToken) =>
        await queries.GetHistoryAsync(customerId, fieldId, cancellationToken) is { } history
            ? TypedResults.Ok(history)
            : TypedResults.NotFound();

    // The route only says it is a GUID. An empty one is a client's mistake (400), and must not reach the
    // domain, which treats an empty customer id as a bug (500).
    private static async ValueTask<object?> RejectEmptyCustomerIdAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next) =>
        context.HttpContext.Request.RouteValues["customerId"] is string id && Guid.TryParse(id, out var customerId) && customerId == Guid.Empty
            ? TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["customerId"] = ["The customer id cannot be empty."] })
            : await next(context);
}
