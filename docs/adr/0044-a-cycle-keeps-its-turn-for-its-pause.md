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

Each app start is a new holder. It renews the turn during slow work. When the work ends, the turn lasts one more pause.
With [fixed times](../cycles.md#take-turns-on-several-servers), it lasts 90 minutes, or three quarters of the time until
the next run if that is shorter.

[`Jobs`](../jobs.md#share-the-jobs-among-several-servers) of one kind share a turn of a minute, and give it back after
their work.

## Why

If two servers start minutes apart, a customer would get two reminders. A lock around the work is free again when the
second one asks.

## Consequences

- A version that starts within the pause sends nothing twice.
- The turn of a crashed server ends by itself. Its work waits.
- Work that lost its turn, or got no answer twice in a row, gets the signal to stop.
- The storage's clock counts.
- A second server doesn't make jobs faster.

## Rejected

- A turn without a holder: slow work could not keep it.
- A lock that its holder opens: a crashed server never does.
- `DistributedLock` or another package: every app would depend on it.
- A turn until the next fixed time: after a change of the pattern, the old turn could block the new time.
- A turn for each job: a server with an old list could still repeat a job.
