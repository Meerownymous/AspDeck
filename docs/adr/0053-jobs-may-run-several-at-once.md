# Jobs may run several at once

## Decision

`.AtOnce(4)` does up to four jobs of one kind at once, in no order:

```csharp
new Jobs<Mail>("mails", mails, mail => smtp.Send(mail)).AtOnce(4)
```

- `Jobs` ask again while jobs run, as soon as the list is empty and fewer run than may. If they find nothing new, they ask behind the
  next end or the pause.
- They know a running job by its `Equals`. If one is missing from the new list, they begin none of it.
- They call the `IBacklog` one call at a time.

## Why

We do not want one hanging mail to hold up all others for an hour. We do not want to send a mail twice.

## Consequences

- Without `.AtOnce(…)`, jobs run [one after another](0045-a-job-ends-once-its-work-is-done.md).
- A record with a list in it does not equal its copy. Such jobs, and those of a backlog that hides running ones, wait for the whole list.
- If the storage takes no outcome, the running jobs go on, and no other one begins.
- A server keeps its [turn](0047-servers-take-turns-at-jobs-of-a-kind.md) while any job runs. A lost turn signals all of them.
- `End` of 2 ms allows about 500 jobs a second, however many run at once.

## Rejected

- The whole list first, then the next question: one hanging job stops the others.
- An id in `IBacklog`, or a function for it: each app would write it, and `Equals` of a record has it.
- Storage calls side by side: each storage would need to be safe for threads, and only very short jobs get faster.

## Measured

A thousand due jobs, in jobs a second:

| At once | Work | `End` | One call at a time | Calls side by side |
| --- | --- | --- | --- | --- |
| 4 | 100 ms | 2 ms | 38 | 38 |
| 16 | 100 ms | 5 ms | 147 | 147 |
| 16 | 10 ms | 1 ms | 723 | 1236 |
| 16 | 10 ms | 5 ms | 171 | 895 |
