# A cycle may run at fixed times

## Decision

A `Cycle` has either a pause or fixed times. A smart sets the times:

```csharp
new Cycle("reminders", () => reminders.Send()).DailyAt(new TimeOnly(3, 0), zone)
new Cycle("reminders", () => reminders.Send()).At("0 3 * * MON", zone)
```

There are also `.WeeklyAt(…)` and `.MonthlyAt(…)`. If there are two of these smarts, the last one counts.

## Why

A reminder should come at 03:00 every day. After a pause, slow work and daylight saving move it.

## Consequences

- If the clock skips the time, the run moves by the skip: 02:30 becomes 03:30.
- If a time comes twice, only the first one counts. Work that runs in every hour runs in both.
- If the app is off, crashes or still works at that time, the run is missed.
- The app doesn't start with an invalid pattern, or with a pause and fixed times. The error names the cycle.
- If a day is missing in a month, `.MonthlyAt(…)` takes the last day. A pattern leaves that month out, as cron does.
- With [turns](0044-a-cycle-keeps-its-turn-for-its-pause.md), each server asks once per run. The turn lasts up to 90
  minutes, or three quarters of the time until the next run.
- If the storage doesn't answer, the server asks again for up to an hour.

## Rejected

- A package such as Cronos: every app [would depend on it](0010-a-package-of-its-own-needs-a-foreign-one.md).
- Making up for a missed run: the app would have to store each run.
- A turn until the next run: after a change of the pattern, the old turn could block the new time.
