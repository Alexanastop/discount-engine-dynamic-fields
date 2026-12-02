# Discount engine and dynamic customer fields

A .NET 10 solution with two parts:

1. **Refactor:** discount calculation as an extensible, unit-testable subsystem outside the database, instead of a stored procedure.
2. **Dynamic fields in customer profile** (in progress): user-defined customer fields, with per-customer values and change history.

## Solution layout

| Project | What it holds |
|---|---|
| `src/Pricing.Domain` | The discount rules: `DiscountCalculator`, `Money`, `DiscountRule`, `DiscountSource`. No database, no framework. |
| `src/Pricing.Application` | `CalculateDiscountsHandler` and the `IDiscountProvider` interface. |
| `src/Infrastructure` | EF Core: the `pricing` and `tenancy` schemas, the three discount providers and the tenant directory. |
| `src/Api` | The endpoint, the tenant check and the error responses; it wires everything together. |
| `src/CustomerFields.*` | Dynamic fields (in progress). |
| `tests/Pricing.Tests` | Unit tests, with no database. |
| `tests/Infrastructure.IntegrationTests` | Integration tests on SQL Server. |
| `tests/CustomerFields.Tests` | Dynamic fields (in progress). |

## Requirements

- Any .NET 10 SDK (`global.json` accepts 10.0.100 or later).
- SQL Server 2022 or later (the Developer edition is free). By default the local default instance with Windows authentication; another server through the environment variable `ConnectionStrings__Default`.

## Run

```
dotnet run --project src/Api
```

That's all it takes. In Development, the default launch profile, the Api uses the local SQL Server from `appsettings.Development.json`, creates the database from the migrations and adds the demo data on startup. Then:

- `src/Api/Api.http` has ready requests, starting with the brief's example (280.70 EUR).
- The OpenAPI document is at `http://localhost:5033/openapi/v1.json`.

Every pricing request carries the tenant in the `X-Tenant-Id` header; see [Assumptions](#assumptions). Outside Development the Api never migrates on startup, and it needs `ConnectionStrings__Default`: it fails at startup without it.

### Tests

```
dotnet test --project tests/Pricing.Tests
dotnet test
```

The first runs the 67 unit tests and needs nothing but the SDK. The second runs everything, including the 55 integration tests, which need SQL Server: they create their own database on it from the migrations and drop it at the end.

## Database

`dotnet run` creates the database by itself in Development. To create it by hand instead:

```
dotnet tool restore
dotnet ef database update --project src/Infrastructure --startup-project src/Infrastructure --context TenancyDbContext
dotnet ef database update --project src/Infrastructure --startup-project src/Infrastructure --context PricingDbContext
dotnet ef database update --project src/Infrastructure --startup-project src/Infrastructure --context CustomerFieldsDbContext
```

This uses `Server=localhost` and the database `DiscountEngineDynamicFields`, or `ConnectionStrings__Default` when it's set. EF Core generates SQL for compatibility level 160 (SQL Server 2022).

Each bounded context has its own DbContext and schema: `pricing` and `customerfields`. The tenants that may use the service are in the `tenancy` schema, shared by every context. No other schema references it with foreign keys, so each context can still move to its own database. The migrations create the tables with check constraints and tenant-aware foreign keys.

The demo data (the brief's example, a second tenant and a suspended one) comes from `TenancyDemoData.SeedAsync` and `PricingDemoData.SeedAsync`, never from the migrations, so it can't reach other environments. The Api adds it on startup in Development, and the integration tests add it to their own database; the commands above don't.

## Topic 1: discount engine

### Design

The discount logic lives in a small domain, with no database and no framework:

- `DiscountCalculator` applies the eligible discounts **in priority order**, each on the price left after the previous ones, and returns a breakdown.
- The priority order is part of the domain: `DiscountSource` (PriceList 1, Promotion 2, Coupon 3; the lower applies first).
- A discount's rule is a `DiscountRule`: `PercentageDiscount` or `FixedAmountDiscount`. Amounts are `Money`: whole cents, an ISO 4217 currency, never negative.

Finding the discounts a customer is entitled to is the part that needs the database or other services. It sits behind one interface of the application layer, `IDiscountProvider`, with one implementation per discount type in the infrastructure. `CalculateDiscountsHandler` asks every provider, then lets the domain apply what they returned.

Dependencies point inward: the Domain depends on nothing, the Application depends on the Domain, and the Infrastructure implements the Application's `IDiscountProvider`. The Api is the composition root: it references the Infrastructure to register everything.

```mermaid
classDiagram
    direction TB
    namespace Api {
        class PricingEndpoints {
            +MapPricingEndpoints()
        }
    }
    namespace Application {
        class CalculateDiscountsHandler {
            +HandleAsync(query, ct) DiscountBreakdown
        }
        class CalculateDiscountsQuery {
            +Guid TenantId
            +Guid CustomerId
            +Money EligibleAmount
            +string[] CouponCodes
        }
        class IDiscountProvider {
            <<interface>>
            +GetEligibleDiscountsAsync(query, ct) EligibleDiscount[]
        }
    }
    namespace Domain {
        class DiscountCalculator {
            <<static>>
            +Apply(price, discounts) DiscountBreakdown
        }
        class EligibleDiscount {
            +string Name
            +DiscountSource Source
            +DiscountRule Rule
        }
        class DiscountSource {
            +string Name
            +int Priority
        }
        class DiscountRule {
            <<abstract>>
            +CalculateOn(currentPrice) Money
            +Describe() string
        }
        class PercentageDiscount {
            +decimal Percent
        }
        class FixedAmountDiscount {
            +Money Amount
        }
        class Money {
            +decimal Amount
            +string Currency
        }
        class DiscountBreakdown {
            +Money OriginalPrice
            +AppliedDiscount[] Discounts
            +Money FinalPrice
        }
        class AppliedDiscount {
            +string Name
            +DiscountSource Source
            +string Rule
            +Money Amount
            +Money PriceBefore
            +Money PriceAfter
        }
    }
    namespace Infrastructure {
        class PriceListDiscountProvider
        class PromotionDiscountProvider
        class CouponDiscountProvider
        class ICouponService {
            <<interface>>
        }
    }

    PricingEndpoints --> CalculateDiscountsHandler : sends the query
    CalculateDiscountsHandler ..> CalculateDiscountsQuery : handles
    CalculateDiscountsHandler --> IDiscountProvider : asks each
    CalculateDiscountsHandler --> DiscountCalculator : applies
    IDiscountProvider <|.. PriceListDiscountProvider
    IDiscountProvider <|.. PromotionDiscountProvider
    IDiscountProvider <|.. CouponDiscountProvider
    CouponDiscountProvider --> ICouponService
    IDiscountProvider ..> EligibleDiscount : returns
    EligibleDiscount --> DiscountSource
    EligibleDiscount --> DiscountRule
    DiscountRule <|-- PercentageDiscount
    DiscountRule <|-- FixedAmountDiscount
    DiscountCalculator ..> DiscountBreakdown : returns
    DiscountBreakdown *-- AppliedDiscount
    note for DiscountSource "PriceList 1, Promotion 2, Coupon 3: the lower applies first"
```

### A request, step by step

```mermaid
sequenceDiagram
    participant C as Client
    participant A as Api
    participant H as CalculateDiscountsHandler
    participant P as Discount providers
    participant D as DiscountCalculator
    C->>A: POST /api/pricing/discounts/calculate, X-Tenant-Id header
    A->>A: validate the body (400), check the tenant (400 or 403)
    A->>H: CalculateDiscountsQuery
    loop price list, promotion, coupon
        H->>P: GetEligibleDiscountsAsync
        P-->>H: eligible discounts, from SQL Server
    end
    H->>D: Apply(price, discounts)
    D-->>H: DiscountBreakdown
    H-->>A: breakdown
    A-->>C: 200 with the breakdown, or 422 if a pricing rule breaks
```

The providers are called one after another, not in parallel: they share one DbContext, which doesn't allow parallel queries. If one fails, the whole calculation fails, because a price without one of the customer's discounts would be wrong.

### The brief's example

`POST /api/pricing/discounts/calculate` for the demo tenant and customer, with 340.00 EUR and the coupon `WELCOME10` (the first request in `src/Api/Api.http`):

| Discount | Source | Rule | Amount | Price after |
|---|---|---|---|---|
| Partner Price List | PriceList | 5% | −17.00 | 323.00 |
| Winter Promotion | Promotion | 10% | −32.30 | 290.70 |
| WELCOME10 | Coupon | 10.00 EUR | −10.00 | 280.70 |

Total discount 59.30 EUR, final price **280.70 EUR**. The same customer id under the second demo tenant gets only that tenant's 20% price list: 272.00 EUR.

### Adding a discount type

A new type, say loyalty points, is a new `IDiscountProvider` that returns its discounts with its own source, for example `new DiscountSource("LoyaltyPoints", 4)`, plus one line in the DI registration. The domain, the handler and the other providers don't change.

### Replacing the stored procedure

Not implemented. This is how the new engine would take over from the stored procedure step by step (the strangler fig pattern), instead of one big switch:

1. The order flow calls an `IDiscountService` instead of the procedure. Its first implementation wraps the procedure, so nothing changes yet.
2. A second implementation calls this engine. Its providers read the same tables the procedure reads, so no data is copied.
3. **Shadow mode**, per tenant: call both, return the procedure's result, and log every difference in the lines or the final price.
4. A tenant with no differences for a while switches to the new engine. The switch is a per-tenant setting; `tenancy.Tenants` is where it would live.
5. When every tenant has switched, the procedure is deleted.

### Assumptions

- **Data:** the `pricing` tables stand in for the price lists, promotions and coupons the ERP already has. In the real system the providers would read the tables the stored procedure reads today; that is what the `IDiscountProvider` boundary allows.
- **Cascading:** each discount is calculated on the price left after the previous ones, as the brief's example shows (10% of 323.00 is 32.30).
- **Rounding:** each line is rounded to cents, half away from zero. A discount never takes the price below zero: it's capped at what is left.
- **Several discounts of one type** apply in a fixed order: price list discounts by their sort order, promotions by start date and then name, and coupons in the order the customer entered them.
- **Who gets what:** a price list belongs to a customer; promotions and coupons apply to every customer of the tenant. A customer without a price list is valid and gets the other discounts.
- **Validity:** promotions and coupons are valid from `ValidFrom` (inclusive) to `ValidTo` (exclusive), compared with the current time in UTC, so consecutive promotions can share a boundary with no gap and no overlap.
- **Coupons** that are unknown, inactive, expired or in another currency are ignored, so a wrong code doesn't block the order. At most 5 per request.
- **Currency:** a fixed discount from a price list or a promotion in another currency than the order is a configuration error. It's returned as 422, because the request is valid but a pricing rule breaks (400 is for invalid requests), and it's logged as a warning. The real fix is to reject such a configuration when it's saved.
- **The amount** in the request is the part of the order that discounts may apply to, as in the brief (340 EUR per 6 months): at most two decimals, and at most one trillion.
- **Tenant:** it comes from the `X-Tenant-Id` header, as a stand-in for a claim of the authenticated user. A missing or invalid header is a 400; an unknown or suspended tenant is a 403, the same answer for both. Checking that the tenant exists and is active is not authorization: a client that knows another tenant's id would get that tenant's prices. Authentication closes that gap.
- **Customer:** pricing doesn't check that the customer exists; that belongs to the customer context.

### What the tests cover

- `tests/Pricing.Tests`, 67 unit tests, with no database: the domain and the handler, including the brief's example, the priority order, cascading, rounding, capping, `Money` and the discount rules.
- `tests/Infrastructure.IntegrationTests`, on SQL Server, 37 tests for pricing and tenancy: tenant isolation by the query filter, check constraints and tenant-aware foreign keys, the three providers, the tenant directory, and the whole calculation from the database to the breakdown.

## Next steps

- **API tests** with `WebApplicationFactory`, which start the Api in memory and send HTTP requests: the tenant header (400, 403), request validation (400) and domain errors as ProblemDetails (422). Left out because the brief asks for a unit-testable subsystem, and the logic under the endpoint is covered: unit tests for the domain and application, integration tests on SQL Server for the data access and tenant isolation. The HTTP layer was checked by hand with `src/Api/Api.http`.
- **Strongly typed ids** (`TenantId`, `CustomerId`) as value objects, so the two Guids can't be swapped by mistake. In a multi-tenant system that is one of the most dangerous mistakes. Left out because the pricing domain doesn't use ids at all (it doesn't know about tenants or customers), so the benefit would be two Guids in one query; they would need a shared kernel for both bounded contexts, plus EF Core value converters and API binding; and the end-to-end tests already catch a swap. In a larger codebase, where ids pass through many layers, they'd be worth it.

## Topic 2: dynamic customer fields

_In progress._ Assumptions so far:

- **A dropdown holds one value.** The brief's dropdowns with several values to choose from are read as dropdowns with several options, of which a customer has one, as a dropdown control works. Multi-select would make the value a set of options and each history entry a list of labels.
- **A text sent to a dropdown is an error (422)**, even a blank one, rather than clearing the customer's choice. A field is cleared by sending neither a text nor an option.
- **Fields and options are deactivated, never deleted**, so the values that use them and their history stay. Deactivation is one-way for now, and a deactivated field keeps its name, so a new field can't take it. Reactivation is a next step.

Known limitation so far:

- **Two deactivations at the same moment can leave a dropdown with no active option.** A dropdown always keeps at least one active option, but two requests that deactivate its last two at the same moment can both succeed: each sees two active options and changes a different row, so nothing conflicts. The field would stay active with no option left to choose; deactivating the field is the way out. The fix is a concurrency token (`rowversion`) on the field, updated with every change to its options, so the second request gets a 409. Left out because it takes two admins changing the same field at the same moment.
