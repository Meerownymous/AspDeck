# A cycle runs when the app starts

## Decision

A `Cycle` with a pause does its work as soon as the app has started, and again after each pause. The pause begins when the work ends:

```csharp
new Cycle("old invitations", TimeSpan.FromMinutes(10), cancel => invitations.RemoveOld(cancel))
```

A smart moves the first run. If there are two, the last one counts:

```csharp
new Cycle(…).FirstRunAt(new TimeOnly(3, 0), zone)
new Cycle(…).FirstRunAfter(TimeSpan.FromMinutes(5))
```

If a run throws, the error is in the log, and the next run still comes. When the app stops, the work gets a signal, and
a wait ends. The app waits up to its `ShutdownTimeout`.

## Why

An app with a new version each day would never do its daily work if the pause came first.

## Consequences

- Work with a long pause has to cope with a run at each start, or [takes
  turns](0044-a-cycle-keeps-its-turn-for-its-pause.md).
- Two runs of a cycle never overlap. If the work never ends, there is no next run.
- Only the first run has a time of day, unless the cycle has [fixed
  times](0056-a-cycle-may-run-at-fixed-times.md).
- The app names the time zone. If the clock skips the time, the run moves on by the skip. If the time comes twice, the
  next one counts.
- The work starts after the server listens, so if the start fails, nothing runs.
- With a pause under a millisecond or over 49 days, the app [doesn't
  start](0002-an-app-put-together-wrong-does-not-start.md).

## Rejected

- The first run after one pause: each start would begin the wait again.
- A pause between two starts of the work: slow work would overlap itself.
- No more runs after a failure: one lost connection would be enough.
