# An app checks every rule

## Decision

An app checks the rules at its records and parameters, such as `[Range]`, without a mark or a call:

```csharp
public sealed record NewOrder(string Item, [Range(1, 99)] int Count);
```

A `RuleFindingInfoResolver` finds them by reflection, once for each record. ASP.NET checks them, as
[ADR 0051](0051-aspnet-validates-a-json-body.md) says.

This takes back a rejection of ADR 0051: AspDeck now uses `ValidationOptions` and its resolvers, which are experimental in
.NET 10.

## Why

We do not want an order of zero teas because somebody forgot `[ValidatableType]`. ASP.NET says nothing about a missing
mark.

## Consequences

- A new .NET may change this API, and then asks for a new AspDeck.
- A rule that nothing checked before now refuses a request.
- Resolvers and options of the app go first, also beside an `AddValidation`.
- A record without a rule costs nothing at a request. Each route builds about 0.15 ms longer, for ASP.NET prepares its
  filter.
- A service or a value with a `BindAsync` is not checked. Each object is checked once, so a body that refers to itself ends.
- A body may be as deep as its JSON. A deeper one gets 400.

## Rejected

- `AddValidation` called by AspDeck: ASP.NET then finds the marked records of AspDeck alone, and each record costs a filter.
- An ingredient `Validation`, or a warning about a missing mark: both can be overlooked.
- A source file in the package that calls `AddValidation`: code would appear in the app that nobody wrote.
- `.Requires("count", …)` at the route: the text and the property drift apart.
