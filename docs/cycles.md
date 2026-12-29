# Cycles

This page has the details of work that repeats. The [tea shop guide](tea-shop.md#a-cycle-repeats-work-by-itself) shows a first cycle.

## Repeat work

> **Ada:** As a user, I want an old invitation to be gone, so nobody uses it by mistake.\
> **Dev:** As a developer, I want to clean up every ten minutes without a second program.

A `Cycle` has a name, a pause and the work it repeats:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Get("/hello", () => "Hello!")),
    // invitations is an object of our own.
    new Cycle(
        "old invitations",
        TimeSpan.FromMinutes(10),
        () => invitations.RemoveOld()
    )
)
```

The work runs as soon as the app has started, and again ten minutes after it ended. Two runs never overlap. An app may have
several cycles, and each runs by itself.

| What happens | What the cycle does |
| --- | --- |
| the work throws | the log has an error with the name, and the next run comes after the pause |
| the app stops during a pause, or ahead of the first run | the wait ends at once |
| the app stops during the work | the app waits for it, as long as the `ShutdownTimeout` of ASP.NET says: 30 seconds for the whole app |
| the app runs on two servers | each of them does the work |
| the pause is below a millisecond or above 49 days, or `.FirstRunAfter(…)` has a time below zero or above 49 days | the app [does not start](adr/0002-an-app-put-together-wrong-does-not-start.md) |

Work that takes long asks for the signal of a stop. It hands the signal on and ends early:

```csharp
new Cycle(
    "old invitations",
    TimeSpan.FromMinutes(10),
    cancel => invitations.RemoveOld(cancel)
)
```

The function gives a `Task`, or does its work before it returns. A `ValueTask` becomes one by `.AsTask()`, or the
cycle does not wait for it.

**Each start of the app runs the work**, [whatever the pause](adr/0031-a-cycle-runs-as-the-app-starts.md). A daily
reminder notes that it was sent, or a new version of the app sends it again.

## Choose the first run

> **Dev:** As a developer, I want the reminders to go out at night, also if I put a new version on the server at noon.

```csharp
new Cycle("reminders", TimeSpan.FromDays(1), () => reminders.Send())
    .FirstRunAt(
        new TimeOnly(3, 0),
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin")
    )
```

`.FirstRunAfter(TimeSpan.FromMinutes(5))` waits for a span of time instead, so the app answers its first visitors in peace. If
a cycle has two of these smarts, the last one counts.

**Only the first run has a time of day.** Each later one follows the pause, so the time moves on:

| What happens | When the next run comes |
| --- | --- |
| the work takes ten minutes | ten minutes later each day: 03:00, 03:10, 03:20 |
| the clocks change to summer time | an hour later by the clock |
| the clocks change to winter time | an hour earlier by the clock |
| the app starts again ahead of 03:00 | at 03:00 |
| the app is off at 03:00, or starts right after it | at 03:00 of the next day, and that night has no run |

The time zone is always ours to name, for a server often runs in UTC. On the day the clocks change:

| The time | The first run |
| --- | --- |
| does not exist, such as 02:30 in Berlin in March | at 03:30, moved on by the hour that is skipped |
| exists twice, such as 02:30 in Berlin in October | at the next of the two |

`new FirstRunTime(…)` and `new FirstRunDelay(…)` are the features behind the smarts, in `AspDeck.Feature`.
`new Cycle(cycle, new FirstRunDelay(span).InProduction())` waits in production alone.

## Grow

As the app grows, the cycle gets a name and what it needs:

```csharp
public sealed class InvitationCleanup(
    IInvitations invitations
) : IngredientEnvelope(
    new Cycle(
        "old invitations",
        TimeSpan.FromMinutes(10),
        cancel => invitations.RemoveOld(cancel)
    )
);
```

An app then lists `new InvitationCleanup(invitations)`. A `Cycle` whose work takes the signal
also takes a `TimeProvider`, so a test waits for no pause.
