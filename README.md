# Discount engine and dynamic customer fields

A .NET 10 solution with two parts:

1. **Refactor**: discount calculation moved out of a stored procedure into an extensible, testable subsystem (`src/Pricing.Domain`, `src/Pricing.Application`).
2. **Dynamic fields in customer profile**: user-defined customer fields with per-customer values and change history (`src/CustomerFields.*`).

## Requirements

- .NET 10 SDK
- SQL Server LocalDB (installed with Visual Studio), or any SQL Server instance via the connection string

## Run

```
dotnet build
dotnet test
dotnet run --project src/Api
```

_Work in progress: design notes, assumptions and diagrams will be added per topic._
