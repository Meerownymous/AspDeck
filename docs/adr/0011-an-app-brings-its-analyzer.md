# An app brings its analyzer

## Decision

The package `AspDeck` carries an analyzer. `DECK1` warns of a `Get` or a `Delete` that takes a record
ASP.NET could fill from a body alone, or a `JsonBody`:

```csharp
new Get("/orders", (NewOrder order) => order.Item)
new Get("/orders").Taking(new JsonBody<NewOrder>())
```

`DECK2` warns of a value with a validation rule that [ASP.NET does not know](0051-aspnet-validates-a-json-body.md):

```csharp
public sealed record NewOrder(string Item, [Range(1, 99)] int Count);

new Post("/orders", (NewOrder order) => order.Item)
new Post("/orders").Taking(new JsonBody<NewOrder>())
```

[`DECK3`](0052-work-is-waited-for-or-stops-the-build.md) stops a build that drops a `Task`.

An app raises one in `.editorconfig`: `dotnet_diagnostic.DECK1.severity = error`.

## Why

We want to see the mistake as we type. By [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md) the app does not
start with the first one, and it takes every value with the second.

We want every app to have the rules, and nobody installs a package they do not know.

## Consequences

[ADR 0051](0051-aspnet-validates-a-json-body.md) lists what passes `DECK2`. For `DECK1`:

- `User` passes, and a record with an attribute such as `[FromBody]`, a `TryParse` or a `BindAsync`.
- A class or an interface passes, for it may be a service. A record as a service gets the warning.
- A function in a variable, a condition or an `AsHttpAnswer` passes until the start.
- A `JsonBody` made outside its route, or in an `HttpMethodRoute`, passes until the start.

The analyzer stays on a version of Roslyn that every SDK of .NET 10 can load.

## Rejected

- A signature that takes parsable values alone: each route would spell its types, and a `User` or a service would have
  no place.
- A package of its own: an app without it sees no warning.
- An error for `DECK1`: a record as a service would stop a working build.
