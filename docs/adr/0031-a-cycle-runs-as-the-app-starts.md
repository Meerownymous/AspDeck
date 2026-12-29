# A cycle runs as the app starts

## Decision

A `Cycle` does its work as soon as the app has started, and again after each pause:

```csharp
new Cycle(
    "old invitations",
    TimeSpan.FromMinutes(10),
    cancel => invitations.RemoveOld(cancel)
)
```

The pause begins as the work ends. A run that throws is an error in the log, and the next one comes.

As the app stops, the work gets a signal and a pause ends at once. The app waits for the work by the `ShutdownTimeout`
of ASP.NET, 30 seconds for the whole app.

## Why

We do not want an app with a new version each day to miss its daily work.

## Consequences

- Work with a long pause has to bear a run at each start. A reminder notes that it was sent.
- Two runs of a cycle never overlap. Work that never ends keeps its next run away, and nothing tells us.
- A cycle has no time of day: each run moves the next one.
- The work starts once the server listens, so an app whose start fails does none.
- The signal reaches all cycles at once. An `OperationCanceledException` after it is no error.
- A pause below a millisecond or above 49 days [keeps the app from starting](0002-an-app-put-together-wrong-does-not-start.md).
  A timer of .NET takes no more.

## Rejected

- The first run after one pause: each start would begin the wait anew.
- A pause between two starts of the work: slow work would overlap itself.
- An end of the cycle after a failure: one lost connection would stop the work until the next start.
