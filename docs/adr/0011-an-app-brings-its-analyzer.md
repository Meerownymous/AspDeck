# AspDeck includes its own analyzer

## Decision

The package `AspDeck` includes an analyzer. `DECK1001_UnfillableRecord` warns you if a `Get` or a `Delete` takes a
`JsonBody`, or a record that ASP.NET could only fill from a body:

```csharp
new Get("/orders", (NewOrder order) => order.Item)
new Get("/orders").Taking(new JsonBody<NewOrder>())
```

[`DECK1002_DroppedTask`](0052-work-is-waited-for-or-stops-the-build.md) stops the build if your code drops a `Task`,
and [`DECK1003_UnansweredRefusal`](0057-a-common-refusal-has-a-usual-answer.md) if a refusal has no answer.

Rules of style are in [`AspDeck.Snippers`](../../src/AspDeck.Snippers/README.md).

An app can turn a warning into an error in `.editorconfig`:
`dotnet_diagnostic.DECK1001_UnfillableRecord.severity = error`.

## Why

An app with this mistake doesn't start, by [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md). The warning
shows it while you type.

Nobody installs a package they don't know.

## Consequences

- `User` gets no warning. A record with an attribute such as `[FromBody]`, a `TryParse` or a `BindAsync` gets none
  either.
- A class or an interface gets no warning, because it may be a service. A record as a service does get one.
- The analyzer doesn't see a function in a variable, a condition or an `AsHttpAnswer`. The app finds it at
  its start.
- Nor does it see a `JsonBody` created outside its route, or in an `HttpMethodRoute`.

Its version of Roslyn loads in every SDK of .NET 10.

## Rejected

- A signature that only takes parsable values: each route would spell out its types, and a `User` or a service would
  have no place.
- A package of its own: an app without it sees no warning.
- An error for `DECK1001_UnfillableRecord`: a record that is a service would stop a working build.
- A warning about a rule that nothing checks: [an app checks every rule](0055-an-app-checks-every-rule.md).
