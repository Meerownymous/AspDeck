# AspDeck includes its own analyzer

## Decision

The package `AspDeck` includes an analyzer. `DECK1001_UnfillableRecord` warns you if a `Get` or a `Delete` takes a
`JsonBody`, or a record that ASP.NET could only fill from a body:

```csharp
new Get("/orders", (NewOrder order) => order.Item)
new Get("/orders").Taking(new JsonBody<NewOrder>())
```

`DECK1002_DroppedTask` stops the build if the work of a `Cycle` or of `Jobs` drops a `Task`, and
[`DECK1003_UnansweredRefusal`](0057-a-common-outcome-has-a-usual-answer.md) if a refusal has no answer.

Rules of style are in [`AspDeck.Snippers`](../../src/AspDeck.Snippers/README.md).

## Why

An app with an unfillable record [doesn't start](0002-an-app-put-together-wrong-does-not-start.md). The warning shows it
while you type.

If a lambda drops a `Task`, C# takes it for an `Action`. The job would end while its email is still on the way. If the
email fails then, nobody sends it again.

Nobody installs a package they don't know.

## Consequences

- A record as a service gets a warning, a class or an interface doesn't.
- The analyzer doesn't see a function in a variable, a condition or an `AsHttpAnswer`. The app finds it at its start.
- A `Task` in a variable or in `_` is allowed.

Its version of Roslyn loads in every SDK of .NET 10.

## Rejected

- A signature that only takes parsable values: a `User` or a service would have no place.
- A package of its own: an app without it sees no warning.
- An error for `DECK1001_UnfillableRecord`: a record that is a service would stop a working build.
- A warning for `DECK1002_DroppedTask`: a lost email is worse than a build that fails.
- Work that returns an `object`, to catch every `Task`: `() => list.Remove(mail)` would not compile.
