using System.Text.Json.Serialization;
using Api.CustomerFields;
using Api.Errors;
using Api.Pricing;
using CustomerFields.Application;
using Infrastructure;
using Infrastructure.CustomerFields.Persistence;
using Infrastructure.Pricing.Persistence;
using Infrastructure.Tenancy.Persistence;
using Microsoft.EntityFrameworkCore;
using Pricing.Application;

var builder = WebApplication.CreateBuilder(args);

// Only appsettings.Development.json has a default (the local SQL Server). Any other environment must set
// ConnectionStrings__Default, and fails here at startup if it doesn't, not at the first request.
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

builder.Services
    .AddTenancyInfrastructure(connectionString)
    .AddPricingApplication()
    .AddPricingInfrastructure(connectionString)
    .AddCustomerFieldsApplication()
    .AddCustomerFieldsInfrastructure(connectionString);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    // Enums travel as their names ("Textbox", "Dropdown") both ways, so the contract reads on its own;
    // a number instead of a name is a 400
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));

    // An unknown property is a 400, never ignored: "value" instead of "optionId" would otherwise clear the
    // customer's value, and "couponCode" instead of "couponCodes" would price the order without the coupon
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
});

// Validates request bodies from their DataAnnotations and IValidatableObject; failures are a 400.
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExceptionToProblemDetailsHandler>();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    await PrepareDevelopmentDatabaseAsync(app);
}

// No UseHttpsRedirection: an API should not redirect, because the client has already sent its data over
// plain HTTP by then. TLS terminates at the gateway or load balancer in front of the service.
app.MapPricingEndpoints();
app.MapCustomerFieldsEndpoints();

await app.RunAsync();

// Development only: create the database from the migrations and add the demo data of the brief's example.
// Other environments apply migrations as a deployment step, never on startup. Customer fields need no demo
// data: Api.http creates its own field on every run.
static async Task PrepareDevelopmentDatabaseAsync(WebApplication app)
{
    await using var scope = app.Services.CreateAsyncScope();

    var tenancy = scope.ServiceProvider.GetRequiredService<TenancyDbContext>();
    await tenancy.Database.MigrateAsync();
    await TenancyDemoData.SeedAsync(tenancy, CancellationToken.None);

    var pricing = scope.ServiceProvider.GetRequiredService<PricingDbContext>();
    await pricing.Database.MigrateAsync();
    await PricingDemoData.SeedAsync(pricing, CancellationToken.None);

    var customerFields = scope.ServiceProvider.GetRequiredService<CustomerFieldsDbContext>();
    await customerFields.Database.MigrateAsync();
}

/// <summary>
/// Public, so a test project can start the Api in memory with WebApplicationFactory. API tests are a
/// next step (see the README); the logic under the endpoint is covered by unit and integration tests.
/// </summary>
public partial class Program;
