# Discount engine and dynamic customer fields

A .NET 10 solution with two parts:

1. **Refactor:** discount calculation as an extensible, unit-testable subsystem outside the database, instead of a stored procedure.
2. **Dynamic fields in customer profile:** user-defined customer fields, with per-customer values and change history.

## Solution layout

| Project | What it holds |
|---|---|
| `src/Pricing.Domain` | The discount rules: `DiscountCalculator`, `Money`, `DiscountRule`, `DiscountSource`. No database, no framework. |
| `src/Pricing.Application` | `CalculateDiscountsHandler` and the `IDiscountProvider` interface. |
| `src/CustomerFields.Domain` | The customer fields rules: `CustomerField` (`TextboxField`, `DropdownField` with its `FieldOption`s), `CustomerFieldValue` with its history, and `FieldValue`. No database, no framework. |
| `src/CustomerFields.Application` | The four command handlers, the repository and read-side interfaces, and the DTOs. |
| `src/Infrastructure` | EF Core: the `pricing`, `customerfields` and `tenancy` schemas, the three discount providers, the customer fields repositories and queries, and the tenant directory. |
| `src/Api` | The endpoints of both topics, the tenant check and the error responses; it wires everything together. |
| `tests/Pricing.Tests` | Unit tests for pricing, with no database. |
| `tests/CustomerFields.Tests` | Unit tests for customer fields, with no database. |
| `tests/Infrastructure.IntegrationTests` | Integration tests on SQL Server, for both topics. |

How AI was used to build this, and how its output was checked: [AI-USAGE.md](AI-USAGE.md).

## Requirements

- Any .NET 10 SDK (`global.json` accepts 10.0.100 or later).
- SQL Server 2022 or later (the Developer edition is free). By default the local default instance with Windows authentication; another server through the environment variable `ConnectionStrings__Default`.

## Run

```
dotnet run --project src/Api
```

That's all it takes. In Development, the default launch profile, the Api uses the local SQL Server from `appsettings.Development.json`, creates the database from the migrations and adds the demo data on startup. Then:

- `src/Api/Api.http` has ready requests: the brief's example (280.70 EUR) first, then the customer fields. Those run in order, each using the responses of earlier ones (`# @name`), which needs Visual Studio 2022 17.12 or later, or the VS Code REST Client.
- The OpenAPI document is at `http://localhost:5033/openapi/v1.json`.

Every request carries the tenant in the `X-Tenant-Id` header; see [Assumptions](#assumptions). Outside Development the Api never migrates on startup, and it needs `ConnectionStrings__Default`: it fails at startup without it.

### Tests

```
dotnet test --project tests/Pricing.Tests
dotnet test --project tests/CustomerFields.Tests
dotnet test
```

The first two run the 67 and 92 unit tests and need nothing but the SDK. The last runs everything, including the 65 integration tests, which need SQL Server: they create their own database on it from the migrations and drop it at the end.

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

The demo data (the brief's example, a second tenant and a suspended one) comes from `TenancyDemoData.SeedAsync` and `PricingDemoData.SeedAsync`, never from the migrations, so it can't reach other environments. The Api adds it on startup in Development, and the integration tests add it to their own database; the commands above don't. Customer fields have no demo data: the `Api.http` requests create their own fields.

## Topic 1: discount engine

### Design

The discount logic lives in a small domain, with no database and no framework:

- `DiscountCalculator` applies the eligible discounts **in priority order**, each on the price left after the previous ones, and returns a breakdown.
- The priority order is part of the domain: `DiscountSource` (PriceList 1, Promotion 2, Coupon 3; the lower applies first).
- A discount's rule is a `DiscountRule`: `PercentageDiscount` or `FixedAmountDiscount`. Amounts are `Money`: whole cents, a three-letter currency code, never negative.

Finding the discounts a customer is entitled to is the part that needs the database or other services. It sits behind one interface of the application layer, `IDiscountProvider`, with one implementation per discount type in the infrastructure. `CalculateDiscountsHandler` asks every provider, then lets the domain apply what they returned.

Dependencies point inward: the Domain depends on nothing, the Application depends on the Domain, and the Infrastructure implements the Application's `IDiscountProvider`. The Api is the composition root: it references the Infrastructure to register everything.

![Class diagram of the discount engine](docs/diagrams/pricing-classes.svg)

<details>
<summary>Mermaid source</summary>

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

</details>

### A request, step by step

![Sequence diagram of a discount calculation](docs/diagrams/pricing-request.svg)

<details>
<summary>Mermaid source</summary>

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

</details>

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
- **Currency:** a percentage fits an order in any currency; a fixed amount only an order in its own currency.
  - A promotion applies to every order of the tenant, in any currency, so a fixed one in another currency is skipped, as a coupon is: "10 EUR off" is right for the tenant's EUR orders.
  - A price list belongs to one customer, who is assumed to order in one currency. A fixed price list discount in another currency is a configuration error: it's returned as 422, because the request is valid but a pricing rule breaks (400 is for invalid requests), and it's logged as a warning. The real fix is to reject such a configuration when it's saved.
  - Only the shape of the currency code is checked: three upper-case letters, as in ISO 4217. Whether the code exists isn't, so "ZZZ" gets the percentages only, since no fixed-amount promotion or coupon matches it, or a 422 if the customer's price list has a fixed amount. In the ERP the right check is not the ISO list but the currencies the tenant sells in: a setting of the tenant, and a next step.
- **The amount** in the request is the part of the order that discounts may apply to, as in the brief (340 EUR per 6 months): at most two decimals, and at most one trillion.
- **Tenant:** it comes from the `X-Tenant-Id` header, as a stand-in for a claim of the authenticated user. A missing or invalid header is a 400; an unknown or suspended tenant is a 403, the same answer for both. Checking that the tenant exists and is active is not authorization: a client that knows another tenant's id would get that tenant's prices. Authentication closes that gap.
- **Customer:** pricing doesn't check that the customer exists; that belongs to the customer context.

### What the tests cover

- `tests/Pricing.Tests`, 67 unit tests, with no database: the domain and the handler, including the brief's example, the priority order, cascading, rounding, capping, `Money` and the discount rules.
- `tests/Infrastructure.IntegrationTests`, on SQL Server, 39 tests for pricing and tenancy: tenant isolation by the query filter, check constraints and tenant-aware foreign keys, the three providers, the tenant directory, and the whole calculation from the database to the breakdown.
- The currency rules of the promotion and coupon providers were also broken on purpose, one at a time, to confirm that a test fails.

## Topic 2: dynamic customer fields

### Design

Two aggregates in `CustomerFields.Domain`, each guarding its own rules:

- **`CustomerField`**, a field definition: a `TextboxField`, or a `DropdownField` with its `FieldOption`s. Each type is its own class, so only a dropdown has options and each type decides which values it accepts; the one switch on the type is where a request becomes a class (`CustomerField.Create`). Defined once, a field appears on every customer's profile.
- **`CustomerFieldValue`**, one customer's value in one field, with its history. The value changes only through `Change`, which records the transition (the old value, the new one and the time) in the same step, so there is never a change without a history entry. Setting the same value again changes and records nothing.

A value is a `FieldValue`: nothing, a text (a textbox) or one option (a dropdown), never both. The history keeps snapshots of what the user saw, the text or the option's label, not ids: a later change to the definition doesn't rewrite the past, and reading the history needs no joins.

The layers are those of Topic 1. The domain has no database and no framework. `CustomerFields.Application` has a handler per command (create a field, set a value, deactivate a field or an option) and a read-only port for the queries (the fields, a customer's profile, a value's history), which go straight from the database to DTOs. `Infrastructure` maps the aggregates with EF Core in the `customerfields` schema, and the `Api` maps HTTP to them.

### Why the two topics differ

The layers are the same, but four choices differ on purpose:

| | Topic 1: pricing | Topic 2: customer fields | Why |
|---|---|---|---|
| **The tenant** | An explicit `TenantId` in the query and in the stored rows. The providers filter by it, and the DbContext's query filter does again. | A shadow property: the DbContext stamps it on new rows and filters every query by it. Commands don't carry it. | A discount provider may call another service, such as a real coupon service, which doesn't share our DbContext and needs the tenant passed to it. In Topic 2 everything stays in one context, so the domain never sees the tenant. |
| **Domain and database** | The domain has no entities, only value objects. Separate persistence models are mapped to domain rules (`DiscountRuleFactory`). | The aggregates are stored directly with EF Core. | The pricing tables stand in for the ones the stored procedure reads today, so their shape belongs to the ERP. Topic 2 is new, so the domain decides the schema. |
| **Reading** | A handler, `CalculateDiscountsHandler`. | A read-only port, `ICustomerFieldQueries`, with no handlers. | The calculation has rules to apply; the Topic 2 reads are plain projections, where a handler would only pass the call through. |
| **API responses** | Their own type, `CalculateDiscountsResponse`. | The application's DTOs. | The pricing results are domain value objects, which shouldn't become the contract; the Topic 2 DTOs are already flat read models. |

### Data model

![ER diagram of the customer fields](docs/diagrams/customer-fields-er.svg)

<details>
<summary>Mermaid source</summary>

```mermaid
erDiagram
    CustomerFields ||--o{ FieldOptions : "a dropdown offers"
    CustomerFields ||--o{ CustomerFieldValues : "has, per customer"
    FieldOptions |o--o{ CustomerFieldValues : "is chosen in"
    CustomerFieldValues ||--|{ CustomerFieldValueChanges : "records every change in"

    CustomerFields {
        uniqueidentifier Id PK
        uniqueidentifier TenantId "unique with Name"
        nvarchar Name "unique per tenant, max 100"
        nvarchar Type "Textbox or Dropdown"
        bit IsActive
        rowversion RowVersion "moves with every change to the field or its options"
    }
    FieldOptions {
        uniqueidentifier Id PK
        uniqueidentifier TenantId FK
        uniqueidentifier FieldId FK "the dropdown"
        nvarchar Label "unique per field, max 100"
        int SortOrder "display order, unique per field"
        bit IsActive
    }
    CustomerFieldValues {
        uniqueidentifier TenantId PK, FK
        uniqueidentifier CustomerId PK "the ERP's customer"
        uniqueidentifier FieldId PK, FK
        nvarchar Text "a textbox's value, max 500"
        uniqueidentifier OptionId FK "a dropdown's value"
        rowversion RowVersion "for changes at the same time"
    }
    CustomerFieldValueChanges {
        bigint Id PK "identity: the order of the changes"
        uniqueidentifier TenantId FK
        uniqueidentifier CustomerId FK
        uniqueidentifier FieldId FK
        nvarchar OldValue "text or label as shown, null for none"
        nvarchar NewValue "null when cleared"
        datetimeoffset ChangedAt "UTC"
    }
```

</details>

- **Tenant:** every table has a `TenantId`. The DbContext sets it on new rows and filters every query by it, and every foreign key includes it, so a row can only point to rows of its own tenant.
- **Constraints:** a field's `Type` is `Textbox` or `Dropdown`; a value has a text or an option, never both; and its option must be one of its own field's options, through a foreign key on `(TenantId, FieldId, OptionId)`. Unique: a field's name in its tenant, and an option's label and sort order in its field.
- **Nothing is deleted:** fields and options are deactivated (`IsActive`), and no foreign key cascades.
- **Concurrency:** each aggregate has a `RowVersion`, and of two changes at the same moment the second gets a 409. On a value, the history never skips a transition. On a field, every change to one of its options updates the field's row too, so two requests that deactivate its last two active options conflict, instead of each passing the "at least one active option" rule for a different row. History rows are listed by their identity key, the order they were saved in, not by `ChangedAt`, which comes from the clock of whichever server saved them.

### API

| Method and path | What it does | Responses |
|---|---|---|
| `GET /api/customer-fields` | Every field, active or not, with its options | 200 |
| `GET /api/customer-fields/{fieldId}` | One field | 200, 404 |
| `POST /api/customer-fields` | A new textbox or dropdown | 201 with `Location`, 400, 409, 422 |
| `POST /api/customer-fields/{fieldId}/deactivate` | Deactivates a field | 204, 404, 409 |
| `POST /api/customer-fields/{fieldId}/options/{optionId}/deactivate` | Deactivates one option | 204, 404, 409, 422 |
| `GET /api/customers/{customerId}/fields` | The customer's profile: every active field, with the customer's value | 200, 400 |
| `PUT /api/customers/{customerId}/fields/{fieldId}` | Sets the value: `{"text": ...}` or `{"optionId": ...}`; without either, a 400 | 200, 400, 404, 409, 422 |
| `DELETE /api/customers/{customerId}/fields/{fieldId}` | Clears the value | 200, 400, 404, 409, 422 |
| `GET /api/customers/{customerId}/fields/{fieldId}/history` | Every transition of the value, oldest first | 200, 404 |

Every endpoint needs the `X-Tenant-Id` header (400, 403), as in Topic 1. Errors are ProblemDetails: 400 for a malformed request, 404 for a field or option that isn't there, 409 for two requests at the same moment, and 422 for a broken rule, with the rule in `detail`. A 409 can be retried: even two identical deactivations at the same moment give a 204 and a 409, and the retry of the second gets a 204. `PUT` and `DELETE` return the transition they recorded, with its time, or `"changed": false` when the value was already the same, so sending either twice changes nothing.

### A value change, step by step

![Sequence diagram of a value change](docs/diagrams/customer-fields-value-change.svg)

<details>
<summary>Mermaid source</summary>

```mermaid
sequenceDiagram
    participant C as Client
    participant A as Api
    participant H as SetCustomerFieldValueHandler
    participant D as Domain
    participant DB as SQL Server
    C->>A: PUT /api/customers/{customerId}/fields/{fieldId}, X-Tenant-Id header
    A->>A: check the tenant (400 or 403) and the customer id (400)
    A->>H: SetCustomerFieldValueCommand
    H->>DB: load the field, with its options
    H->>D: field.ValueFrom(text, optionId)
    D-->>H: the new value, or a broken rule (422)
    H->>DB: load the customer's value, without its history
    H->>D: value.Change(field, newValue, now)
    D-->>H: the transition, or no change
    H->>DB: save the value and its transition in one transaction
    DB-->>H: saved, or a conflict (409)
    H-->>A: the transition
    A-->>C: 200 with the transition and its time
```

</details>

### Assumptions

- **A dropdown holds one value.** The brief's dropdowns with several values to choose from are read as dropdowns with several options, of which a customer has one, as a dropdown control works. Multi-select would make the value a set of options and each history entry a list of labels.
- **A text sent to a dropdown is an error (422)**, rather than clearing the customer's choice.
- **Clearing is its own request**, `DELETE`. A `PUT` always sets a value: one without a text or an option, or with a blank text, is a 400. In JavaScript `JSON.stringify({ text: undefined })` is `{}`, so if `{}` cleared, a client bug would erase the customer's value without an error.
- **A definition is fixed once created:** its name, type and options. Changing them would change the meaning of the values that already exist; renaming and adding options are next steps.
- **Fields and options are deactivated, never deleted**, so the values that use them and their history stay. Deactivation is one-way for now, and a deactivated field keeps its name, so a new field can't take it. Reactivation is a next step.
- **The profile shows the active fields only.** A deactivated field's values stay, and its history can still be read.
- **Customers live in the ERP**, so a customer id isn't checked: a customer with no values gets every field empty. As in Topic 1, the same customer id can exist in two tenants, each with its own values.
- **The history records what the user saw**, in the order the changes were saved, with the time in UTC. It doesn't record who made a change: there are no users here yet, only a tenant (see next steps).
- **Names and labels ignore case**, as SQL Server's usual case-insensitive collation does (this server's is `SQL_Latin1_General_CP1_CI_AS`). On a case-sensitive database, "Notes" and "notes" could both exist. Two labels that only the collation treats as the same, such as "Straße" and "Strasse", are a 422.
- **Limits**, for sanity rather than from the brief: names and labels up to 100 characters, a text up to 500, and up to 50 options in a dropdown.
- **An unknown JSON property is a 400**, in both topics. Ignored, it would silently drop part of a request: an order would be priced without its coupon ("couponCode" instead of "couponCodes").

### What the tests cover

- `tests/CustomerFields.Tests`, 92 unit tests, with no database: the field types and the values they accept, value changes and their history, deactivation, and the four handlers against an in-memory store and a fixed clock.
- `tests/Infrastructure.IntegrationTests`, on SQL Server, 26 tests for customer fields: each field loads as its own type with its options, the tenant on every row and the query filters, the check constraint and the foreign keys, the four conflicts as 409s, and the whole flow through the real handlers and queries.
- Each rule was also broken on purpose, one at a time, to confirm that a test fails (26 mutations in the domain and the handlers, 13 in the infrastructure).

## Next steps

Both topics:

- **API tests** with `WebApplicationFactory`, which start the Api in memory and send HTTP requests: the tenant header (400, 403), request validation (400), not found (404), conflicts (409) and domain errors (422) as ProblemDetails. Left out because the brief asks for the logic, and the logic under the endpoints is covered: unit tests for the domains and handlers, integration tests on SQL Server for the data access and tenant isolation. The HTTP layer was checked by hand with `src/Api/Api.http`.
- **Authentication:** the tenant from a claim of the authenticated user instead of a header, and then the history can record who made each change.

Topic 1:

- **Strongly typed ids** (`TenantId`, `CustomerId`) as value objects, so the two Guids can't be swapped by mistake. In a multi-tenant system that is one of the most dangerous mistakes. Left out because the pricing domain doesn't use ids at all (it doesn't know about tenants or customers), so the benefit would be two Guids in one query; they would need a shared kernel for both bounded contexts, plus EF Core value converters and API binding; and the end-to-end tests already catch a swap. In a larger codebase, where ids pass through many layers, they'd be worth it.
- **The currencies a tenant sells in**, as a setting of the tenant: a request in any other currency would be a 400. Today only the code's shape is checked.

Topic 2:

- **Renaming a field and adding options.** The history already keeps the labels as they were, so the past stays readable; the definition would need a history of its own.
- **Reactivating** a field or an option.
- **Multi-select dropdowns:** the value becomes a set of options, and each history entry a list of labels.
- **ETag and If-Match on a value.** The `rowversion` stops two saves at the same moment, but a client that edits a copy loaded minutes ago still overwrites a newer value; the history shows both. With If-Match it would get a 412 instead.
- **Paging for the history**, which grows with every change.
