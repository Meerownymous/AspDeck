# An app checks every rule

## Decision

An app checks the rules on its records and parameters, such as `[Range]`. There is nothing to mark or call:

```csharp
public sealed record NewOrder(string Item, [Range(1, 99)] int Count);
```

A `RuleFindingInfoResolver` finds the rules by reflection, once for each record. The filter of ASP.NET checks them, also
for a `JsonBody`.

The resolvers of ASP.NET are experimental in .NET 10.

## Why

If somebody forgets `[ValidatableType]`, a customer can order zero teas. ASP.NET says nothing about the missing mark.

A route must not lose its `[Range]` if it changes from a function to `.Taking(…)`.

## Consequences

- A new .NET may change this API, and then needs a new AspDeck.
- A record without a rule costs nothing at a request. Each route takes about 0.15 ms longer to build, because ASP.NET
  prepares its filter. A value with a rule takes about 0.3 ms longer to build.
- A service or a value with a `BindAsync` is not checked.

## Rejected

- Our own check of a `JsonBody`: over time, its answer could differ from the one of ASP.NET.
- AspDeck calls `AddValidation`: ASP.NET then only finds the marked records of AspDeck, and each record costs a filter.
- An ingredient `Validation`, or a warning about a missing mark: both can be overlooked.
- A source file in the package that calls `AddValidation`: the app would contain code that nobody wrote.
- `.Requires("count", …)` at the route: the text and the property could drift apart.
