# A list of pauses says when a failed job runs again

## Decision

You give `Jobs` a list of pauses for failed jobs. After each pause the job gets one more try. At the end of the list it
fails for good:

```csharp
new Jobs<Payment>("payments", payments, payment => bank.Pay(payment))
    .WithRetries(new SingleTry())
```

| List | Pauses |
| --- | --- |
| `GrowingPauses` | 13, each twice as long as the one before, from a minute to a day. The default |
| `EndlessTries` | those of another list, and then its last one again and again |
| `SingleTry` | none |

A function may choose the list by the exception.

## Why

A mail server may be down for a whole weekend, and the email should still go out. But if a card is declined, we must not
charge it 14 times.

## Consequences

- An app can pass its own `IEnumerable<TimeSpan>`, or change a list with LINQ.
- The [count of failed tries](0045-a-job-ends-once-its-work-is-done.md) is the position in the list.
- `SingleTry` only covers a failure that the app sees. After a crash or a stop the job runs again, so a payment needs an
  id that the bank recognizes.
- A pause never grows beyond a day. The last of 14 tries comes about 3.4 days after the first.
- If the function throws, or a pause is below a millisecond or above 49 days, the job fails for good. A payment then
  waits for a person.

## Rejected

- Ten tries by default: they end after eight and a half hours.
- An interface for the rule: a .NET list is enough, and its end means "no more" without null.
- `Fail` before a single try: whenever the app stops during a payment, a person would have to step in.
- A random part in each pause: jobs run one after another or
  [a fixed number at once](0053-jobs-may-run-several-at-once.md), so they never rush the mail server.
