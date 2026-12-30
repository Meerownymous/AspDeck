# Servers take turns at jobs of a kind

## Decision

One server at a time does `Jobs` with [turns, as a cycle has](0044-a-cycle-keeps-its-turn-for-its-pause.md).
They stand last or come by `.WithTurns(…)`:

```csharp
new Jobs<Mail>("mails", mails, mail => smtp.Send(mail), turns)
```

A server takes the turn `jobs mails` for a minute. It asks for due jobs, does them and gives the turn back.
Slow work takes the turn again each 20 seconds. A server without the turn asks again after the pause of the jobs, or
after a minute if that is shorter.

## Why

We do not want a customer to get the same mail twice if the shop runs on two servers.

## Consequences

- The jobs of one kind keep their [order](0045-a-job-ends-once-its-work-is-done.md) across all servers, unless [several run at once](0053-jobs-may-run-several-at-once.md).
- A second server makes the jobs of one kind no faster.
- After a crash the jobs wait a minute at most, and then for the next question. A stop gives the turn back.
- A server that lost its turn begins no further job. Work gets the signal of a stop, and no try counts.
- The server still stores the end of a done job without its turn.
- Idle `Jobs` ask the storage three times each five seconds on each server.
- A cycle of the same name has a turn of its own.

## Rejected

- A turn for each job: it costs two more calls, needs an id and leaves a row. A server with an old list could still
  repeat a job.
- A turn kept between two questions: a stop would need a rule of its own.
