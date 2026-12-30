# A failed job waits by a list of pauses

## Decision

A list of pauses says how `Jobs` go on after a failed job. Each pause gives one more try, and the job fails for
good at the end of the list:

```csharp
new Jobs<Payment>("payments", payments, payment => bank.Pay(payment))
    .WithRetries(new SingleTry())
```

| List | Pauses |
| --- | --- |
| `GrowingPauses` | 13, each twice as long as the one before, from a minute to a day. The default |
| `EndlessTries` | those of another list, the last one without end |
| `SingleTry` | none |

A function may choose the list by the exception.

## Why

We want a mail to be tried again if the mail server is down over a weekend. We do not want to charge a declined card 14 times.

## Consequences

- An app hands over its own `IEnumerable<TimeSpan>`, or changes one by LINQ.
- The [count of failed tries](0045-a-job-ends-once-its-work-is-done.md) is the place in the list.
- `SingleTry` holds for a failure the app sees. After a crash or a stop the job runs again, so a payment needs an id that
  the bank knows again.
- A pause stops growing at a day. The last of 14 tries comes about 3.4 days after the first.
- If the function throws, or a pause is below a millisecond or above 49 days, the job fails for good. A payment then waits for a person.

## Rejected

- Ten tries by default: they end after eight and a half hours.
- An interface for the rule: a list of .NET says it, and its end means "no more" without null.
- `Fail` ahead of a single try: each stop of the app during a payment would need a person.
- A random part in each pause: jobs run one after another or by [a fixed number at once](0053-jobs-may-run-several-at-once.md), so they never rush the mail server.
