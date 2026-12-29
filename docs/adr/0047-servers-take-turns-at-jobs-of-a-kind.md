# Servers take turns at jobs of a kind

## Decision

`.WithTurns(…)` lets one server at a time do the jobs of a `JobWorker`. It takes the
[`ITurns` of a cycle](0044-a-cycle-keeps-its-turn-for-its-pause.md):

```csharp
new JobWorker<Mail>("mails", mails, mail => smtp.Send(mail))
    .WithTurns(new PostgresTurns(database))
```

The worker takes the turn `job worker mails` for a minute. It asks for due jobs, does them and gives the turn back.
Slow work takes the turn again each 20 seconds. A server without the turn asks again after the pause of the worker, or
after a minute if that is shorter.

## Why

We do not want a customer to get the same mail twice if the shop runs on two servers.

## Consequences

- The jobs of one kind keep their [order](0045-a-job-ends-once-its-work-is-done.md) across all servers.
- A second server takes over work, and makes the jobs of one kind no faster.
- After a crash the jobs wait a minute at most, and then for the next question. A stop gives the turn back.
- A worker that lost its turn begins no further job. Work gets the signal of a stop, and no try counts.
- The worker still stores the end of a done job without its turn.
- An idle worker asks the storage three times each five seconds.
- A cycle of the same name has a turn of its own.

## Rejected

- A turn for each job: it costs two more calls, needs an id and leaves a row. A server with an old list could still
  repeat a job.
- A turn kept between two questions: a stop would need a rule of its own.
