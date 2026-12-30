# A job ends once its work is done

## Decision

`Jobs` do the due jobs of one kind, one after another or [several at once](0053-jobs-may-run-several-at-once.md). The
app stores the jobs in an `IBacklog`:

```csharp
new Jobs<Mail>("mails", mails, (mail, cancel) => smtp.Send(mail, cancel))
```

| `IBacklog<TJob>` | What it does |
| --- | --- |
| `DueJobs()` | returns the jobs to do now, each with its failed tries |
| `End(job)` | ends a job that is done |
| `Postpone(job, failedTries, pause)` | stores the count, and the job is due after the pause |
| `Fail(job)` | keeps the job as failed |

AspDeck asks for due jobs when the app starts. If it finds none, it asks again five seconds later. A failed job gets
[14 tries with growing pauses](0046-a-failed-job-waits-by-a-list-of-pauses.md).

## Why

If the app stops while it sends an email, the customer [still has to get it](0007-an-app-keeps-its-jobs.md).

## Consequences

- A job runs twice if the app ends after the work and before `End` is stored.
- If `End`, `Postpone` or `Fail` throws, AspDeck calls it again after the pause. Other jobs of this kind wait.
- These three may be called twice for one job.
- If work returns after the signal of a stop, it counts as done. If it throws then, the job runs again, and the try
  doesn't count.
- The storage measures the pause with its own clock.
- Two servers may do the same job, unless they [take turns](0047-servers-take-turns-at-jobs-of-a-kind.md).
- Work returns a `Task` or a `ValueTask`, or is done when it returns. If it drops one of them,
  [the build fails](0052-work-is-waited-for-or-stops-the-build.md).

## Rejected

- `End` before the work: a crash would lose the email.
- [Functions](0036-an-interface-names-a-concept.md) instead of `IBacklog`: four of them would share one storage.
- Asking for one job at a time: a list can be empty, so it needs no null, and we ask less often.
- Several jobs of one kind at once by default: an email could overtake an older one.
