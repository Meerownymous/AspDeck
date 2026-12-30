# A cycle keeps its turn for its pause

## Decision

A `Cycle` with turns runs on one server at a time. It gets them last, or by `.WithTurns(…)`:

```csharp
new Cycle("reminders", TimeSpan.FromDays(1), () => reminders.Send(), turns)
```

The app implements `ITurns`:

```csharp
Task<bool> Take(string name, Guid holder, TimeSpan span, CancellationToken cancel = default);
```

Each app start is a new holder. It takes the turn for one pause, at least a minute. Slow work takes it again at
each third of that span. As the work ends, the turn lasts one more pause.

A server without the turn asks again each minute, or after a shorter pause.

## Why

We do not want a customer to get two reminders if two servers start minutes apart. A lock around the work is
free again as the second one asks.

## Consequences

- A new version that starts within the pause sends nothing twice.
- The turn of a crashed server ends by itself. Its work waits.
- If `Take` throws, the cycle logs it, starts no work and asks again.
- Work that lost its turn, or got no answer twice, gets the signal of a stop.
- The first run of `.FirstRunAt(…)` waits for the turn of an earlier run.
- The clock of the storage counts.
- With a clock, `.WithTurns(…)` alone adds turns.
- An app that stops while it asks gives the turn back by a span of zero.

## Rejected

- A turn without a holder: slow work could not keep it.
- A lock that its holder opens: a crashed server never does.
- `DistributedLock` or another package: every app [would depend on it](0010-a-package-of-its-own-needs-a-foreign-one.md).
- [A function](0036-an-interface-names-a-concept.md): cycles and [jobs](0047-servers-take-turns-at-jobs-of-a-kind.md) both take turns.
