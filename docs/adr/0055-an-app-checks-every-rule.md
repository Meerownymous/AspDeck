# An app checks every rule

## Decision

An app checks the rules on its records and parameters, such as `[Range]`. There is nothing to mark or call:

```csharp
public sealed record NewOrder(string Item, [Range(1, 99)] int Count);
```

A `RuleFindingInfoResolver` finds the rules by reflection, once for each record. ASP.NET checks them, as
[ADR 0051](0051-aspnet-validates-a-json-body.md) says.

This takes back a rejection in ADR 0051: AspDeck now uses `ValidationOptions` and its resolvers, which are experimental
in .NET 10.

## Why

If somebody forgets `[ValidatableType]`, a customer can order zero teas. ASP.NET says nothing about the missing mark.

## Consequences

- A new .NET may change this API, and then needs a new AspDeck.
- A rule that nothing checked before now refuses requests.
- The resolvers and options of the app go first, even with an `AddValidation`.
- A record without a rule costs nothing at a request. Each route takes about 0.15 ms longer to build, because ASP.NET
  prepares its filter.
- A service or a value with a `BindAsync` is not checked. Each object is checked once, so a body may refer to itself.
- A body may be as deep as its JSON allows. A deeper one gets 400.

## Rejected

- AspDeck calls `AddValidation`: ASP.NET then only finds the marked records of AspDeck, and each record costs a filter.
- An ingredient `Validation`, or a warning about a missing mark: both can be overlooked.
- A source file in the package that calls `AddValidation`: the app would contain code that nobody wrote.
- `.Requires("count", …)` at the route: the text and the property could drift apart.
