# An app stores its own jobs

## Decision

AspDeck does work outside a request in two ways. A `Cycle` [repeats work](0031-a-cycle-runs-as-the-app-starts.md).
`Jobs` do work that survives a restart. The app keeps the jobs in its own storage, behind an interface:

| `IBacklog<TJob>` | What it does |
| --- | --- |
| `DueJobs()` | returns the jobs to do now, each with its failed tries |
| `End(job)` | ends a job that is done |
| `Postpone(job, failedTries, pause)` | stores the count, and the job is due after the pause |
| `Fail(job)` | keeps the job as failed |

A job ends only after its work is done. The app says
[how often a failed job is tried](../jobs.md#choose-how-often-a-failed-job-is-retried).

## Why

If the app stopped right after it saved an order, the customer would never get the email. An app with Apia saves the
order and the job in one commit.

## Consequences

- A job may run twice if the app stops in the middle of it. An email can arrive twice. So can a payment, even with a
  single try.
- If `End`, `Postpone` or `Fail` throws, AspDeck calls it again after the pause. Other jobs of this kind wait.
- The storage measures the pause with its own clock.
- An app without storage can only use cycles.
- Only `AspDeck.Testing` has a backlog in memory, so no app loses jobs by accident.

## Rejected

- Jobs in the memory of the process: a restart loses them.
- A storage for jobs in AspDeck: it could not share a commit with the order.
- `End` before the work: a crash would lose the email.
- Functions instead of `IBacklog`: four of them would share one storage.
- One fixed behaviour for failed jobs: an email and a payment need different ones.
- Several jobs of one kind at once by default: an email could overtake an older one.
