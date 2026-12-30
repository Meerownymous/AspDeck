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
| the app runs on two servers | each of them does the work, unless they [take turns](#take-turns-on-several-servers) |
| the pause is below a millisecond or above 49 days, or `.FirstRunAfter(…)` has a time below zero or above 49 days | the app [does not start](adr/0002-an-app-put-together-wrong-does-not-start.md) |

Work that takes long asks for the signal of a stop. It hands the signal on and ends early:

```csharp
new Cycle(
    "old invitations",
    TimeSpan.FromMinutes(10),
    cancel => invitations.RemoveOld(cancel)
)
```

The function gives a `Task` or a `ValueTask`, or does its work before it returns. The page about
jobs shows [what to write for the other forms](jobs.md#give-the-work-as-a-function), and which work stops the build.

**Each start of the app runs the work**, [whatever the pause](adr/0031-a-cycle-runs-as-the-app-starts.md). A daily
reminder notes that it was sent or [takes turns](#take-turns-on-several-servers), or a new version of the app sends it again.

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

## Take turns on several servers

> **Ada:** As a user, I want one reminder a day, however many servers the shop has.\
> **Dev:** As a developer, I want to add a server without a second mail.

```csharp
new Cycle(
    "reminders",
    TimeSpan.FromDays(1),
    cancel => reminders.Send(cancel),
    new PostgresTurns(database)
)
```

`.WithTurns(new PostgresTurns(database))` behind a cycle does the same, also for one with [a clock](#grow). If a cycle gets
turns twice, the last ones count.

The server that has the turn does the work and keeps the turn for one pause after it. The others ask again each minute,
or after the pause if that is shorter. The name tells the turns apart, so each cycle needs its own.
[`Jobs`](jobs.md#share-the-jobs-among-several-servers) of the same name have another turn.

| What happens | What the cycle does |
| --- | --- |
| two servers start minutes apart | the first one works, and the second one waits until the pause is over |
| a new version starts within the pause | it does no work until the pause is over |
| the work takes longer than the pause | the server takes its turn again meanwhile, and the others wait |
| the server crashes or stops | another one works when it asks next after the turn is over. A turn lasts one pause, and at least a minute while the work runs |
| the server crashes or stops during the work | the rest of that work waits for the next turn too |
| the work throws | the log has an error, and no server tries again ahead of the next turn |
| the storage is down as the cycle asks | the log has an error, no work runs, and the cycle asks again after a minute or the shorter pause |
| the storage gives no answer for ten seconds | the same |
| the storage is down as slow work takes its turn again | the log has an error, and the work goes on until a second question in a row fails |
| two such questions in a row fail, or another server has the turn | the work gets the signal of a stop, and the log has a warning |
| the app stops while it asks | it gives the turn back, so another server can work |

Work that ignores the signal goes on beside that of the other server.

**A crash or an outage can cut a daily run in two.** The next run comes up to a day later, and it does not know which
mails were sent. For mails to many customers, a cycle runs often and
[stores a job for each mail](jobs.md#send-a-daily-mail-to-many-customers). The remaining mails go out once a server runs again.

**At the time of `.FirstRunAt(…)` a server asks for the first time.** The work waits if the turn of an earlier run lasts
longer. If the last run ended at 03:10, a new version asks at 03:00 and works soon after 03:10. A new name for the cycle
starts afresh.

### Keep the turns in a database

AspDeck has the interface `ITurns`, and the app has the storage. In Postgres it is one table and one statement:

```sql
CREATE TABLE turns (
    name text PRIMARY KEY,
    holder uuid NOT NULL,
    ends_at timestamptz NOT NULL
);
```

```csharp
public sealed class PostgresTurns(NpgsqlDataSource database) : ITurns
{
    public async Task<bool> Take(
        string name,
        Guid holder,
        TimeSpan span,
        CancellationToken cancel = default
    )
    {
        await using var command =
            database.CreateCommand(
                """
                INSERT INTO turns (name, holder, ends_at)
                VALUES (
                    @name,
                    @holder,
                    now() + make_interval(secs => @seconds)
                )
                ON CONFLICT (name) DO UPDATE
                SET holder = excluded.holder, ends_at = excluded.ends_at
                WHERE turns.ends_at <= now()
                    OR turns.holder = excluded.holder
                """
            );
        command.Parameters.AddWithValue("name", name);
        command.Parameters.AddWithValue("holder", holder);
        command.Parameters.AddWithValue("seconds", span.TotalSeconds);
        return await command.ExecuteNonQueryAsync(cancel) == 1;
    }
}
```

The statement changes one row if the turn is free or ours, and none otherwise. An `ITurns` over another storage keeps
these promises:

| Promise | Without it |
| --- | --- |
| reading and writing are one step, so of several who ask at once one gets the turn | two servers send the reminder |
| the holder who has the turn gets it again, and the new span begins now, also if it is shorter | slow work loses its turn |
| one clock counts for all, such as `now()` of the database | a server whose clock is ahead takes a turn too early |
| a span of zero gives the turn back | a stop at the wrong moment costs the reminder of a day |
| the turn is stored before `Take` answers `true`, and it survives a restart of the storage | a restart gives the turn to a second server |
| `Take` throws if the storage is down, and ends on the signal of `cancel` | the log says nothing of the outage, and a stop waits for the answer, ten seconds at most |

For a test, the package `AspDeck.Testing` has [turns in memory](tests.md#test-work-that-several-servers-share).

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
also takes a `TimeProvider`, so [a test waits for no pause](tests.md#test-a-failed-job).
