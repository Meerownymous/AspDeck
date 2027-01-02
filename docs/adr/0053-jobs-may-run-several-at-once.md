# Several jobs may run at once

## Decision

`.AtOnce(4)` runs up to four jobs of one kind at once, in no order:

```csharp
new Jobs<Mail>("mails", mails)
    .AtOnce(4)
    .Doing(mail => smtp.Send(mail))
```

- If the list is empty and another job may run, `Jobs` ask for new ones while the others run. If there are none, they
  ask again after the next end or the pause.
- They recognize a running job by its `Equals`. If one is missing from the new list, they start none of that list.
- They make one call to the `IBacklog` at a time.

## Why

One email that hangs could hold up all others for an hour. No email should go out twice.

## Consequences

- Without `.AtOnce(…)`, jobs run [one after another](0007-an-app-keeps-its-jobs.md).
- A record with a list in it does not equal its copy. Such jobs, and those of a backlog that hides running ones, wait
  until the whole list is done.
- If the storage can't store an outcome, the running jobs go on, and no other one starts.
- A server keeps its [turn](0044-a-cycle-keeps-its-turn-for-its-pause.md) while any job runs. If it loses the turn, all
  get the signal.
- An `End` of 2 ms allows about 500 jobs a second, however many run at once.

## Rejected

- Finishing the whole list first: one job that hangs stops the others.
- An id in `IBacklog`, or a function for it: each app would write it, and a record already has `Equals`.
- Several storage calls at the same time: each storage would need to be thread-safe, and only very short jobs get
  faster.

## Measured

A thousand due jobs, in jobs per second:

| At once | Work | `End` | One call at a time | Several calls at the same time |
| --- | --- | --- | --- | --- |
| 4 | 100 ms | 2 ms | 38 | 38 |
| 16 | 100 ms | 5 ms | 147 | 147 |
| 16 | 10 ms | 1 ms | 723 | 1236 |
| 16 | 10 ms | 5 ms | 171 | 895 |
