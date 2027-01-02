# A cycle runs when the app starts

## Decision

A `Cycle` with a pause does its work as soon as the app has started, and again after each pause. The pause begins when
the work ends:

```csharp
new Cycle("old invitations", TimeSpan.FromMinutes(10))
    .Doing(cancel => invitations.RemoveOld(cancel))
```

`.FirstRunAt(…)` and `.FirstRunAfter(…)` move the first run.

Instead of a pause, a cycle may have [fixed times](../cycles.md#run-at-fixed-times):

```csharp
new Cycle("reminders")
    .DailyAt(new TimeOnly(3, 0), zone)
    .Doing(() => reminders.Send())
new Cycle("reminders")
    .At("0 3 * * MON", zone)
    .Doing(() => reminders.Send())
```

If a run throws, the error is in the log, and the next run still comes. When the app stops, the work gets a signal.

## Why

An app with a new version each day would never do its daily work if the pause came first.

A reminder should come at 03:00 every day. After a pause, slow work and daylight saving move it.

## Consequences

- Work with a long pause has to cope with a run at each start, or
  [takes turns](0044-a-cycle-keeps-its-turn-for-its-pause.md).
- Two runs of a cycle never overlap.
- If the app is off or still works at a fixed time, that run is missed.
- The work starts after the server listens.
- With a pause under a millisecond or over 49 days, the app
  [doesn't start](0002-an-app-put-together-wrong-does-not-start.md).

## Rejected

- The first run after one pause: each start would begin the wait again.
- A pause between two starts of the work: slow work would overlap itself.
- No more runs after a failure: one lost connection would be enough.
- Making up for a missed run: the app would have to store each run.
- A package such as Cronos for the pattern: every app would depend on it.
