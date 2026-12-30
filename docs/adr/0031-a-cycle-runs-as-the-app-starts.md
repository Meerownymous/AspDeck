# A cycle runs as the app starts

## Decision

A `Cycle` does its work as soon as the app has started, and again after each pause. The pause begins as the work ends:

```csharp
new Cycle("old invitations", TimeSpan.FromMinutes(10), cancel => invitations.RemoveOld(cancel))
```

A smart moves the first run. Of two, the last one counts:

```csharp
new Cycle(…).FirstRunAt(new TimeOnly(3, 0), zone)
new Cycle(…).FirstRunAfter(TimeSpan.FromMinutes(5))
```

A run that throws is an error in the log, and the next one comes. As the app stops, the work gets a signal and a wait
ends. The app waits by its `ShutdownTimeout`.

## Why

We do not want an app with a new version each day to miss its daily work.

## Consequences

- Work with a long pause has to bear a run at each start, or [takes turns](0044-a-cycle-keeps-its-turn-for-its-pause.md).
- Two runs of a cycle never overlap. Work that never ends keeps its next run away.
- Only the first run has a time of day. Each run moves the next one, and so does daylight saving.
- The app names the time zone. A time the clock skips moves on by the skip. Of one that comes twice, the next counts.
- The work starts once the server listens, so an app whose start fails does none.
- A pause below a millisecond or above 49 days [keeps the app from starting](0002-an-app-put-together-wrong-does-not-start.md).

## Rejected

- The first run after one pause: each start would begin the wait anew.
- A pause between two starts of the work: slow work would overlap itself.
- An end of the cycle after a failure: one lost connection would do that.
