# AspDeck waits for the work, or the build fails

## Decision

The work of a `Cycle` or of `Jobs` returns a `Task`, a `ValueTask` or nothing:

```csharp
new Jobs<Mail>("mails", mails, mail => smtp.Send(mail))
new Jobs<Invoice>("invoices", invoices, invoice => printer.Print(invoice))
```

If a lambda drops a `Task`, C# takes it for an `Action`. The rule `DECK1002_DroppedTask` of
[our analyzer](0011-an-app-brings-its-analyzer.md) reports that as an error:

```csharp
new Jobs<Mail>("mails", mails, mail => { smtp.Send(mail); })
```

## Why

Otherwise [the job would end](0045-a-job-ends-once-its-work-is-done.md) while its email is still on the way. If the
email fails then, nobody sends it again.

And if a printer prints right away, nobody wants to write `return Task.CompletedTask` after it.

## Consequences

- An `async` lambda returns a `Task`, because the other two forms have a lower `OverloadResolutionPriority`.
- `DECK1002_DroppedTask` reports an `async void`.
- `DECK1002_DroppedTask` also reports a `ValueTask<int>`, because C# doesn't turn it into a `ValueTask`.
- A `Task` in a variable or in `_` is allowed, and so is a function or method that was made elsewhere.
- Work with `cancel` returns a `Task`. If it returns a `ValueTask`, the build fails, and `.AsTask()` helps.

## Rejected

- A `ValueTask` for work with `cancel`: it needs eight more constructors, and `.AsTask()` is short.
- A function that returns an `object`, to catch every `Task`: `() => list.Remove(mail)` would no longer compile.
- A warning: a lost email is worse than a build that fails.
