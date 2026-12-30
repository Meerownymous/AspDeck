# Work is waited for, or it stops the build

## Decision

The work of a `Cycle` or of `Jobs` gives a `Task`, a `ValueTask` or nothing:

```csharp
new Jobs<Mail>("mails", mails, mail => smtp.Send(mail))
new Jobs<Invoice>("invoices", invoices, invoice => printer.Print(invoice))
```

A lambda that drops a `Task` is an `Action` for C#. There the rule `DECK1002_DroppedTask` of
[our analyzer](0011-an-app-brings-its-analyzer.md) is an error:

```csharp
new Jobs<Mail>("mails", mails, mail => { smtp.Send(mail); })
```

## Why

We do not want [a job to end](0045-a-job-ends-once-its-work-is-done.md) while its mail is still on the way. If the mail
fails then, nobody sends it again.

We do not want to write `return Task.CompletedTask` behind a printer that prints at once.

## Consequences

- An `async` lambda gives a `Task`, for the other two forms have a lower `OverloadResolutionPriority`.
- `DECK1002_DroppedTask` reports an `async void`.
- `DECK1002_DroppedTask` also reports a `ValueTask<int>`, for C# turns it into no `ValueTask`.
- A `Task` in a variable or in `_` passes, and so does a function or method made elsewhere.
- Work with `cancel` gives a `Task`. A `ValueTask` fails the build there, and `.AsTask()` helps.

## Rejected

- A `ValueTask` for work with `cancel`: it needs eight more constructors, and `.AsTask()` is short.
- A function that gives an `object`, to catch every `Task`: `() => list.Remove(mail)` would no longer compile.
- A warning: a lost mail is worse than a build that stops.
