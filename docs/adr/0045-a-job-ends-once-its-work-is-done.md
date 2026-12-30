# A job ends once its work is done

## Decision

`Jobs` do the due jobs of one kind, one after another or [several at once](0053-jobs-may-run-several-at-once.md). The app keeps these in an `IBacklog`:

```csharp
new Jobs<Mail>("mails", mails, (mail, cancel) => smtp.Send(mail, cancel))
```

| `IBacklog<TJob>` | What it does |
| --- | --- |
| `DueJobs()` | gives the jobs to do now, each with its failed tries |
| `End(job)` | ends a job that is done |
| `Postpone(job, failedTries, pause)` | stores the count, and the job is due after the pause |
| `Fail(job)` | keeps the job as failed |

AspDeck asks for due jobs as the app starts, and again five seconds after it found none. A failed job gets
[14 tries with growing pauses](0046-a-failed-job-waits-by-a-list-of-pauses.md).

## Why

We want [no order without its mail](0007-an-app-keeps-its-jobs.md) if the app stops while it sends one.

## Consequences

- A job runs twice if the app ends between its work and a stored `End`.
- If `End`, `Postpone` or `Fail` throws, AspDeck calls it again after the pause. Other jobs of this kind wait.
- The last three may come twice for one job.
- Work that returns after the signal of a stop counts as done. If it throws then, the job runs again, and no try counts.
- The storage counts the pause by its own clock.
- Two servers may do the same job, unless they [take turns](0047-servers-take-turns-at-jobs-of-a-kind.md).
- Work gives a `Task` or a `ValueTask`, or is done as it returns. Work that drops one [stops the build](0052-work-is-waited-for-or-stops-the-build.md).

## Rejected

- `End` ahead of the work: a crash would lose the mail.
- [Functions](0036-an-interface-names-a-concept.md) in place of `IBacklog`: four of them share one storage.
- One job for each question: a list says "none" without null, and saves questions.
- Several jobs of one kind at once by default: a mail could overtake an older one.
