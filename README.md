# Discount engine and dynamic customer fields

A .NET 10 solution with two parts:

1. **Refactor**: discount calculation moved out of a stored procedure into an extensible, testable subsystem (`src/Pricing.Domain`, `src/Pricing.Application`).
2. **Dynamic fields in customer profile**: user-defined customer fields with per-customer values and change history (`src/CustomerFields.*`).

## Requirements

- .NET 10 SDK
- SQL Server 2022 or later (the Developer edition is free); by default the local default instance with Windows authentication

## Database

Each bounded context has its own DbContext and schema; pricing uses the `pricing` schema. The tenants that may use the service are in the `tenancy` schema, shared by every context; no other schema references it with foreign keys, so each context can still move to its own database. The EF Core migrations create the tables, with check constraints and tenant-aware foreign keys.

Demo data that reproduces the brief's example (340 EUR with 5%, 10% and 10 EUR off gives 280.70 EUR) is added by a separate step, `TenancyDemoData.SeedAsync` and `PricingDemoData.SeedAsync`, not by the migrations, so it never reaches other environments. The integration tests run it after creating their database; the Api runs it on startup in Development.

```
dotnet tool restore
dotnet ef database update --project src/Infrastructure --startup-project src/Infrastructure --context TenancyDbContext
dotnet ef database update --project src/Infrastructure --startup-project src/Infrastructure --context PricingDbContext
```

This uses `Server=localhost` and the database `DiscountEngineDynamicFields` by default. For another server, set the environment variable `ConnectionStrings__Default`. EF Core generates SQL for compatibility level 160 (SQL Server 2022).

## Run

```
dotnet build
dotnet test
dotnet run --project src/Api
```

`dotnet run` starts the Api in Development: it uses the local SQL Server from `appsettings.Development.json`, applies the migrations and adds the demo data on startup. `src/Api/Api.http` has ready requests, including the brief's example. In any other environment the Api needs `ConnectionStrings__Default`, and fails at startup without it.

Every pricing request carries the tenant in the `X-Tenant-Id` header. A missing or invalid header is a 400, and an unknown or suspended tenant is a 403 (the same answer for both), so no pricing query runs for a tenant that isn't registered. In production the tenant would come from the authenticated user's token instead of a header.

The integration tests in `tests/Infrastructure.IntegrationTests` need the same SQL Server. They create their own database on it from the migrations and drop it at the end.

## Next steps

- **API tests** with `WebApplicationFactory`, which start the Api in memory and send HTTP requests: the tenant header (400, 403), request validation (400) and domain errors as ProblemDetails (422). Left out because the brief asks for a unit-testable subsystem, and the logic under the endpoint is covered: unit tests for the domain and application, integration tests on SQL Server for the data access and tenant isolation. The HTTP layer was checked by hand with `src/Api/Api.http`.
- **Strongly typed ids** (`TenantId`, `CustomerId`) as value objects, so the two Guids can't be swapped by mistake. In a multi-tenant system that is one of the most dangerous mistakes. Left out because the pricing domain doesn't use ids at all (it doesn't know about tenants or customers), so the benefit would be two Guids in one query; they would need a shared kernel for both bounded contexts, plus EF Core value converters and API binding; and the end-to-end tests already catch a swap. In a larger codebase, where ids pass through many layers, they'd be worth it.

_Work in progress: design notes, assumptions and diagrams will be added per topic._
