# Servers take turns at jobs of one kind

## Decision

If `Jobs` have [turns, as a cycle can](0044-a-cycle-keeps-its-turn-for-its-pause.md), only one server at a time does
them. The turns are the last argument, or come by `.WithTurns(…)`:

```csharp
new Jobs<Mail>("mails", mails, mail => smtp.Send(mail), turns)
```

A server takes the turn `jobs mails` for a minute. It asks for due jobs, does them and gives the turn back. During slow
work it takes the turn again every 20 seconds. A server without the turn asks again after the pause of the jobs, or
after a minute if that is shorter.

## Why

If the shop runs on two servers, a customer could get the same email twice.

## Consequences

- The jobs of one kind keep their [order](0045-a-job-ends-once-its-work-is-done.md) across all servers, unless
  [several run at once](0053-jobs-may-run-several-at-once.md).
- A second server doesn't make them faster.
- After a crash the jobs wait a minute at most, and then until a server asks. A server that stops gives the turn back.
- A server that lost its turn starts no further job. Running work gets the signal of a stop, and the try doesn't count.
- The server stores the end of a done job even without the turn.
- Idle `Jobs` call the storage three times every five seconds on each server.
- A cycle with the same name has its own turn.

## Rejected

- A turn for each job: it costs two more calls, needs an id and leaves a row. A server with an old list could still
  repeat a job.
- Keeping the turn between two questions: a stop would need its own rule.
