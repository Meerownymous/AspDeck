# Cycles

This page is about work that repeats. You can see a first cycle in the [tea shop
guide](tea-shop.md#a-cycle-repeats-work-by-itself).

## Repeat work

> **Ada:** As a user, I want old invitations to disappear, so nobody uses one by mistake.\
> **Dev:** As a developer, I want to clean up every ten minutes without a second program.

A `Cycle` has a name and a pause, and `.Doing(…)` gives it the work:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Get("/hello", () => "Hello!")),
    // invitations is an object you write.
    new Cycle("old invitations", TimeSpan.FromMinutes(10))
        .Doing(() => invitations.RemoveOld())
)
```

The work runs as soon as the app has started. When it is done, the cycle waits ten minutes and runs it again. Two runs
never overlap. An app can have several cycles, and they don't wait for each other.

| What happens | What the cycle does |
| --- | --- |
| the work throws, or [returns a refusal](#when-the-work-refuses) | it logs an error with its name, and the next run comes after the pause |
| the app stops during a pause, or before the first run | it stops waiting right away |
| the app stops during the work | the app waits for the work until the `ShutdownTimeout` of ASP.NET is over. That is 30 seconds for the whole app |
| the app runs on two servers | each of them does the work, unless they [take turns](#take-turns-on-several-servers) |
| the cycle has no `.Doing(…)` or more than one | the app [doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md) |
| the pause is below a millisecond or above 49 days, or `.FirstRunAfter(…)` has a time below zero or above 49 days | the app [doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md) |

If your work takes long, let it take the signal that the app is stopping. Pass the signal on, and the work can end
early:

```csharp
new Cycle("old invitations", TimeSpan.FromMinutes(10))
    .Doing(cancel => invitations.RemoveOld(cancel))
```

The function returns a `Task` or a `ValueTask`, or does its work before it returns. The page about jobs shows [what to
write for other functions](jobs.md#give-the-work-as-a-function), and which code doesn't compile.

**The work runs each time the app starts**, [no matter how long the pause
is](adr/0031-a-cycle-runs-as-the-app-starts.md). So a daily reminder should remember that it was sent, or [take
turns](#take-turns-on-several-servers). Otherwise, each new version of the app sends it again.

### When the work refuses

If your function returns an `IRefusal` of [Replycate](https://github.com/Meerownymous/Replycate), alone or in a `OneOf`,
the run has failed. The log shows the refusal, such as `Unavailable { The mail server is down. }`.

A lambda with a block drops what it calls, so this one never sees a refusal: `async () => { await reminders.Send(); }`.
Write `() => reminders.Send()` instead.

## Choose the first run

> **Dev:** As a developer, I want the reminders to go out at night, even if I deploy a new version at noon.

```csharp
new Cycle("reminders", TimeSpan.FromDays(1))
    .FirstRunAt(
        new TimeOnly(3, 0),
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin")
    ).Doing(() => reminders.Send())
```

If every run should come at the same time, [use fixed times](#run-at-fixed-times). With
`.FirstRunAfter(TimeSpan.FromMinutes(5))`, the cycle waits for five minutes instead, so the app can answer its
first visitors in peace. If a cycle has two of these smarts, the last one counts.

**You only set the time of day for the first run.** Each later run comes after the pause, so the time shifts:

| What happens | When the next run comes |
| --- | --- |
| the work takes ten minutes | ten minutes later each day: 03:00, 03:10, 03:20 |
| the clocks change to summer time | an hour later by the clock |
| the clocks change to winter time | an hour earlier by the clock |
| the app starts again before 03:00 | at 03:00 |
| the app is off at 03:00, or starts right after it | at 03:00 on the next day, so there is no run that night |

You always have to give the time zone, because a server often runs in UTC. This is what happens on the day the clocks
change:

| The time | The first run |
| --- | --- |
| doesn't exist, such as 02:30 in Berlin in March | comes at 03:30, because the clock skips an hour |
| exists twice, such as 02:30 in Berlin in October | comes at whichever of the two is next |

The features behind these smarts are `new FirstRunTime(…)` and `new FirstRunDelay(…)`, in `AspDeck.Feature`. If the
cycle should only wait in production, write
`new Cycle("reminders", pause, new FirstRunDelay(span).InProduction())`.

## Run at fixed times

> **Ada:** As a user, I want my reminder every day at the same time.\
> **Dev:** As a developer, I want to choose that time without calculating a pause.

Leave out the pause, and say when the work runs:

```csharp
var berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
var night = new TimeOnly(3, 0);

// Every day at 03:00.
new Cycle("reminders")
    .DailyAt(night, berlin)
    .Doing(() => reminders.Send())

// Every Monday at 03:00.
new Cycle("reminders")
    .WeeklyAt(DayOfWeek.Monday, night, berlin)
    .Doing(() => reminders.Send())

// On the first of each month at 03:00.
new Cycle("reminders")
    .MonthlyAt(1, night, berlin)
    .Doing(() => reminders.Send())
```

For everything else, there is `.At(…)` with a cron pattern:

```csharp
// Every 15 minutes from 08:00 to 17:45, from Monday to Friday.
new Cycle("reminders")
    .At("*/15 8-17 * * MON-FRI", berlin)
    .Doing(() => reminders.Send())
```

A pattern has five fields, with spaces between them:

| Field | Values |
| --- | --- |
| minute | 0 to 59 |
| hour | 0 to 23 |
| day of the month | 1 to 31 |
| month | 1 to 12, or `JAN` to `DEC` |
| weekday | 0 to 7, or `SUN` to `SAT`. Both 0 and 7 are Sunday |

In each field, you can write `*` for every value, `1-5` for a range, `1,15` for a list and `*/10` for every tenth value.
A step also works for a range, such as `8-17/2`.
The two fields for days work together as in cron:

| The two days | When the work runs |
| --- | --- |
| both are set, such as `0 3 1 * MON` | on every first of the month and on every Monday |
| one of them begins with `*`, such as `0 3 */2 * MON` | on days that fit both, here every Monday with an odd date |

The work only runs at its times, so a start of the app changes nothing. If a cycle has two of these smarts, the last one
counts.

| What happens | What the cycle does |
| --- | --- |
| the app is off at 03:00 | it leaves this run out, and the next one comes at the next time |
| the server sleeps at 03:00 and wakes within an hour | it runs right away. If the next time is less than two hours after 03:00, it only waits for half of that time |
| the server sleeps longer | it leaves this run out |
| the work still runs when the next time comes | it leaves that time out |
| the clock skips the time, such as 02:30 in Berlin in March | it runs at 03:30 on that day |
| the time comes twice, such as 02:30 in Berlin in October | it runs at the first one. If the work runs in every hour of the day, it runs in both |
| a month has no 31st | `.MonthlyAt(31, …)` runs on the last day. A pattern leaves out this month |
| the pattern is invalid, or the cycle also has a pause | the app doesn't start, and the error names the cycle |
| you add `.FirstRunAfter(…)` or `.FirstRunAt(…)` | it leaves out all times before that moment |

The features behind these smarts are `DailyRunTime`, `WeeklyRunTime`, `MonthlyRunTime` and `CronRunTimes`, in
`AspDeck.Feature`. [ADR 0031](adr/0031-a-cycle-runs-as-the-app-starts.md) explains the reasons.

## Take turns on several servers

> **Ada:** As a user, I want one reminder a day, no matter how many servers the shop has.\
> **Dev:** As a developer, I want to add a server, and nobody gets a second email.

```csharp
new Cycle("reminders", TimeSpan.FromDays(1))
    .WithTurns(new PostgresTurns(database))
    .Doing(cancel => reminders.Send(cancel))
```

If you give a cycle turns twice, the last ones count.

The server that has the turn does the work. After the work, it keeps the turn for one more pause. The others ask again
every minute, or after the pause if that is shorter. AspDeck tells the turns apart by name. If two cycles with turns have
the same one, the app [doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md).
[`Jobs`](jobs.md#share-the-jobs-among-several-servers) with the same name have a separate turn.

| What happens | What the cycle does |
| --- | --- |
| two servers start a few minutes apart | the first one works, and the second one waits until the pause is over |
| a new version starts during the pause | it doesn't work until the pause is over |
| the work takes longer than the pause | the server renews its turn in the meantime, and the others wait |
| the server crashes or stops | when the turn is over, the next server that asks does the work. A turn lasts one pause, and at least a minute while the work runs |
| the server crashes or stops during the work | the rest of that work also waits for the next turn |
| the work throws | it logs an error, and no server tries again before the next turn |
| the storage is down when the cycle asks for its turn | it logs an error and doesn't work. It asks again after a minute, or after the pause if that is shorter |
| the storage doesn't answer for ten seconds | the same |
| the storage is down when the cycle renews its turn during slow work | it logs an error, and the work goes on until renewing fails a second time in a row |
| renewing fails twice in a row, or another server has the turn | the work gets the signal to stop, and the cycle logs a warning |
| the app stops while the cycle asks for its turn | it gives the turn back, so another server can work |

If your work ignores the signal, it keeps running while the other server works too.

A cycle with [fixed times](#run-at-fixed-times) takes turns with `.WithTurns(…)`:

```csharp
new Cycle("reminders")
    .DailyAt(new TimeOnly(3, 0), berlin)
    .WithTurns(new PostgresTurns(database))
    .Doing(cancel => reminders.Send(cancel))
```

It asks differently from a cycle with a pause:

| What happens | What the cycle does |
| --- | --- |
| it is 03:00 | each server asks once, and the one that gets the turn does the work |
| the work is done | the server keeps the turn for 90 minutes, or for three quarters of the time until the next run if that is shorter. So the clocks of your servers may differ a little |
| the storage is down at 03:00 | the server asks again every minute, for up to an hour. If the next run comes sooner, it asks more often and stops halfway |
| the server crashes or stops during the work | no other server does the rest. The next run comes at the next time |
| an earlier version of the cycle still has a turn, for example for a pause of a day | the work misses its first run. If you give the cycle a new name, it doesn't wait for the old turn |

**A crash or an outage can interrupt a daily run.** The next run comes up to a day later, and it doesn't know which
emails were sent. If you send emails to many customers, let the cycle run often and [store a job for each
email](jobs.md#send-a-daily-email-to-many-customers). The remaining emails then go out as soon as a server runs again.

**With `.FirstRunAt(…)`, you set when a server asks for its turn for the first time.** If the turn of an earlier run
lasts longer, the work has to wait. Say the last run ended at 03:10. A new version then asks at 03:00 and works soon
after 03:10. If you give the cycle a new name, it doesn't wait for the old turn.

### Keep the turns in a database

AspDeck has the interface `ITurns`, and your app provides the storage. In Postgres, you need one table and one
statement:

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

The statement changes one row if the turn is free or already belongs to this server. Otherwise it changes none. If you
write an `ITurns` for another storage, it has to keep these promises:

| Promise | What happens without it |
| --- | --- |
| it reads and writes in one step, so only one server gets the turn if several ask at once | two servers send the reminder |
| the holder who has the turn gets it again, and the new span begins now, even if it is shorter | slow work loses its turn |
| all servers use the same clock, such as `now()` of the database | a server whose clock is ahead takes a turn too early |
| a span of zero gives the turn back | if the app stops at the wrong moment, there is no reminder that day |
| the turn is stored before `Take` returns `true`, and it survives a restart of the storage | after a restart, a second server gets the turn too |
| `Take` throws if the storage is down, and it ends when `cancel` gives the signal | you don't see the outage in the log, and an app that stops waits up to ten seconds for the answer |

For your tests, the package `AspDeck.Testing` has [turns in memory](tests.md#test-work-that-several-servers-share).

## Let a use case do the work

> **Ada:** As a user, I want the shop to forget my old orders.\
> **Dev:** As a developer, I want a job that reads like a route.

With the package [`AspDeck.Eluvion`](use-cases.md), a cycle runs a use case. In `.Taking(…)`, you say which wish it gets:

```csharp
new Cycle("old orders")
    .DailyAt(new TimeOnly(3, 0), berlin)
    .Doing(
        new OrderDeletion(orders)
            .Taking(() =>
                new(
                    settings.Value("Orders:Days", 365)
                        .Ranged(1, 3_650)
                        .Value()
                )
            )
    )
```

C# knows the class of the wish from the use case, so `new(…)` is enough. Every run gets a new wish, with the date of that
run for example. A cycle with a pause takes a use case too.

The app also makes one wish when it starts, only to find an unusable setting. So your function runs once more than the
use case, and should only read values.

| What happens | What the app does |
| --- | --- |
| a setting has an unusable value | it doesn't start, and the message names the setting |
| your function throws before a later run | it logs an error with the name of the cycle, and the next run comes as usual |
| the use case returns a refusal, such as an `Unavailable` | it logs an error with the name of the cycle and the refusal, and the next run comes as usual |
| the use case returns anything else | it logs nothing |

So a refusal of your own needs the interface `IRefusal`, or the cycle takes it for a good outcome.

A use case without a wish needs no `.Taking(…)`:

```csharp
new Cycle("cleanup", TimeSpan.FromDays(1))
    .Doing(new Cleanup(orders))
```

Without a use case, a [`LazyIngredient`](settings.md#read-a-value) reads the setting when the app starts.

## Grow

When your app gets more cycles, add each one to the list of the app. Don't hide it in a class of your own, so the list
shows what runs and when:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Get("/hello", () => "Hello!")),
    new Cycle("old invitations", TimeSpan.FromMinutes(10))
        .Doing(cancel => invitations.RemoveOld(cancel)),
    new Cycle("reminders")
        .DailyAt(new TimeOnly(3, 0), berlin)
        .Doing(() => reminders.Send())
)
```

You can also give a cycle a `TimeProvider`, so [your
tests don't have to wait](tests.md#test-a-failed-job).
