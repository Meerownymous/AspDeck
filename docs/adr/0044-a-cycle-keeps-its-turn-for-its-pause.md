# A cycle keeps its turn during its pause

## Decision

A `Cycle` with turns runs on one server at a time. The turns are the last argument, or come by `.WithTurns(…)`:

```csharp
new Cycle("reminders", TimeSpan.FromDays(1), () => reminders.Send(), turns)
```

The app implements `ITurns`:

```csharp
Task<bool> Take(string name, Guid holder, TimeSpan span, CancellationToken cancel = default);
```

Each app start is a new holder. It takes the turn for one pause, at least a minute. Slow work takes it again after each
third of that time. When the work ends, the turn lasts one more pause.

A server without the turn asks again every minute, or after a shorter pause.

## Why

If two servers start minutes apart, a customer would get two reminders. A lock around the work is free again when the
second one asks.

## Consequences

- A version that starts within the pause sends nothing twice.
- The turn of a crashed server ends by itself. Its work waits.
- If `Take` throws, the cycle logs it and asks again.
- Work that lost its turn, or got no answer twice in a row, gets the signal to stop.
- The first run of `.FirstRunAt(…)` waits for the turn of an earlier run.
- The storage's clock counts.
- With a clock or [fixed times](0056-a-cycle-may-run-at-fixed-times.md), only `.WithTurns(…)` adds turns.
- An app that stops while it asks gives the turn back with a span of zero.

## Rejected

- A turn without a holder: slow work could not keep it.
- A lock that its holder opens: a crashed server never does.
- `DistributedLock` or another package: every app
  [would depend on it](0010-a-package-of-its-own-needs-a-foreign-one.md).
- [A function](0036-an-interface-names-a-concept.md): cycles and [jobs](0047-servers-take-turns-at-jobs-of-a-kind.md)
  both take turns.
