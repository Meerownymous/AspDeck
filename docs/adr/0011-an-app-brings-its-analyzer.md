# An app brings its analyzer

## Decision

The package `AspDeck` carries an analyzer. Its rule `DECK1` warns of a `Get` or a `Delete` that takes a record ASP.NET
could fill from a body alone, or a `JsonBody`:

```csharp
new Get("/orders", (NewOrder order) => order.Item)
new Get("/orders").Taking(new JsonBody<NewOrder>())
```

An app raises it in `.editorconfig`: `dotnet_diagnostic.DECK1.severity = error`.

## Why

We want to see the mistake as we type. By [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md) the app does not
start, and that shows only once we run it.

We want every app to have the rule, and nobody installs a package they do not know.

## Consequences

- A record with an attribute such as `[FromBody]`, or with a `TryParse` or a `BindAsync` of its own, passes. So does `User`.
- A class or an interface passes, for it may be a service. A record that is a service gets the warning all the same.
- A function that a variable holds or a condition picks passes, and so does one in an `AsHttpAnswer`. The check at start
  finds it.
- A `JsonBody` gets the warning in the wish of a use case. One made outside its
  route, or in an `HttpMethodRoute`, passes until the start.
- The analyzer stays on a version of Roslyn that every SDK of .NET 10 can load.

## Rejected

- A signature that takes parsable values alone: each route would spell its types, and a `User` or a service would have
  no place.
- A package of its own: an app without it would never see the warning.
- An error: a record that is a service would stop a build that works.
